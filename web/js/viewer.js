import * as THREE from 'three';
import { OrbitControls } from 'three/addons/controls/OrbitControls.js';
import { GLTFLoader } from 'three/addons/loaders/GLTFLoader.js';

const DEFAULT_TARGET = new THREE.Vector3(0, 0.0, 0.02);
/* The default view sits above the face so both shoulder triggers stay in
   frame; a straight-on camera hides L2 and R2 behind the shell. */
const VIEWS = {
  front: { pos: [0, 0.78, 1.74], target: [0, 0.02, 0.02] },
  back:  { pos: [0, 0.78, -1.74], target: [0, 0.02, 0.02] },
  top:   { pos: [0, 1.7, 0.04], target: [0, 0.0, 0.02] },
  left:  { pos: [-1.68, 0.22, 0.02], target: [0, 0.0, 0.02] },
  right: { pos: [1.68, 0.22, 0.02], target: [0, 0.0, 0.02] },
};

const VERT = `
  uniform float uOffset;
  varying vec3 vN;
  varying vec3 vV;
  void main() {
    vec3 p = position + normal * uOffset;
    vec4 mv = modelViewMatrix * vec4(p, 1.0);
    vN = normalize(normalMatrix * normal);
    vV = normalize(-mv.xyz);
    gl_Position = projectionMatrix * mv;
  }
`;

const FRAG = `
  uniform vec3 uColor;
  uniform float uOpacity;
  uniform float uRim;
  uniform float uPulse;
  varying vec3 vN;
  varying vec3 vV;
  void main() {
    float ndv = abs(dot(normalize(vN), normalize(vV)));
    float rim = pow(1.0 - ndv, 2.2);
    float a = uOpacity * (0.55 + 0.45 * uPulse) + rim * uRim * (0.55 + 0.45 * uPulse);
    gl_FragColor = vec4(uColor * (0.85 + rim * 1.6), a);
  }
`;

function makeGlowMaterial(color, opacity, rim) {
  return new THREE.ShaderMaterial({
    uniforms: {
      uColor: { value: new THREE.Color(color) },
      uOpacity: { value: opacity },
      uRim: { value: rim },
      uOffset: { value: 0.008 },
      uPulse: { value: 0.0 },
    },
    vertexShader: VERT,
    fragmentShader: FRAG,
    transparent: true,
    depthWrite: false,
    depthTest: true,
    blending: THREE.AdditiveBlending,
    side: THREE.FrontSide,
  });
}

function makeContactTexture() {
  const size = 256;
  const canvas = document.createElement('canvas');
  canvas.width = size; canvas.height = size;
  const ctx = canvas.getContext('2d');
  const grad = ctx.createRadialGradient(size / 2, size / 2, 2, size / 2, size / 2, size / 2);
  grad.addColorStop(0, 'rgba(0,0,0,0.62)');
  grad.addColorStop(0.45, 'rgba(0,0,0,0.24)');
  grad.addColorStop(1, 'rgba(0,0,0,0)');
  ctx.fillStyle = grad;
  ctx.fillRect(0, 0, size, size);
  const tex = new THREE.CanvasTexture(canvas);
  tex.colorSpace = THREE.SRGBColorSpace;
  return tex;
}

function easeOutCubic(t) {
  return 1 - Math.pow(1 - t, 3);
}

export class ControllerViewer {
  constructor(options = {}) {
    this.container = options.container;
    this.onReady = options.onReady || (() => {});
    this.onError = options.onError || (() => {});
    this.onProgress = options.onProgress || (() => {});
    this.onHover = options.onHover || (() => {});
    this.onPick = options.onPick || (() => {});
    this.onStickDrag = options.onStickDrag || (() => {});
    this.onTriggerHold = options.onTriggerHold || (() => {});
    this.onRender = options.onRender || (() => {});
    this.onLoadState = options.onLoadState || (() => {});

    this.theme = options.theme || 'midnight';
    this.hovered = null;
    this.hoverHighlightEnabled = true;
    this.selected = null;
    this.flashUntil = new Map();
    this.meshes = new Map();
    this.bodyMeshes = [];
    this.pickables = [];
    this.anchors = {};
    this.renderRequested = true;
    this.running = false;
    this.active = true;
    this.loaded = false;
    this.pickEnabled = options.pickEnabled !== false;
    this.autoRotate = false;
    this.tween = null;
    this.lastHoverAt = 0;
    this.pointer = new THREE.Vector2();
    this.raycaster = new THREE.Raycaster();
    this.pointerDown = null;
    this.pointersSuspended = false;
    this.suspendedControlsEnabled = false;
    this.stickDragEnabled = false;
    this.stickDrag = null;
    this.triggerHoldEnabled = false;
    this.triggerHold = null;
    this.stickCaps = {};
    this.stickCapMaterial = null;
    this.hoverFrame = 0;
    this._resizeObserver = null;

    window.__PS5KBMViewer = this;
    this._initRenderer();
    this._initScene();
    this._initLights();
    this._initFloor();
    this._initEvents();
    this._load();
  }

  _initRenderer() {
    this.lowPower = (navigator.hardwareConcurrency && navigator.hardwareConcurrency <= 4) ||
      (navigator.deviceMemory && navigator.deviceMemory <= 4);
    try {
      this.renderer = new THREE.WebGLRenderer({
        antialias: true,
        alpha: true,
        powerPreference: 'high-performance',
        preserveDrawingBuffer: new URLSearchParams(location.search).has('capture'),
      });
    } catch (err) {
      this.onError('WebGL is unavailable on this PC. The mapping editor still works; try updating your graphics driver or enabling hardware acceleration in Edge.', err);
      return;
    }
    const dprCap = this.lowPower ? 1.15 : 1.5;
    this.renderer.setPixelRatio(Math.min(window.devicePixelRatio || 1, dprCap));
    this.renderer.outputColorSpace = THREE.SRGBColorSpace;
    this.renderer.toneMapping = THREE.ACESFilmicToneMapping;
    this.renderer.toneMappingExposure = 1.08;
    this.renderer.shadowMap.enabled = !this.lowPower;
    this.renderer.shadowMap.type = THREE.PCFSoftShadowMap;
    this.renderer.domElement.setAttribute('aria-label', 'Interactive 3D DualSense controller');
    this.renderer.domElement.className = 'controller-canvas';
    this.container.appendChild(this.renderer.domElement);
  }

  _initScene() {
    if (!this.renderer) return;
    this.scene = new THREE.Scene();
    this.camera = new THREE.PerspectiveCamera(30, 1, 0.05, 30);
    this.camera.position.set(...VIEWS.front.pos);
    this.controls = new OrbitControls(this.camera, this.renderer.domElement);
    this.controls.target.copy(DEFAULT_TARGET);
    this.controls.enableDamping = true;
    this.controls.dampingFactor = 0.08;
    this.controls.minDistance = 0.82;
    this.controls.maxDistance = 3.2;
    this.controls.enablePan = false;
    this.controls.rotateSpeed = 0.72;
    this.controls.zoomSpeed = 0.72;
    this.controls.autoRotateSpeed = 1.4;
    this.controls.minPolarAngle = 0.12;
    this.controls.maxPolarAngle = Math.PI - 0.12;
    this.controls.addEventListener('change', () => this.requestRender());
    this.controls.addEventListener('start', () => {
      this.cancelTween();
      this.container.classList.add('is-orbiting');
    });
    this.controls.addEventListener('end', () => this.container.classList.remove('is-orbiting'));
    this._resize();
  }

  _initLights() {
    if (!this.renderer) return;
    this.scene.add(new THREE.HemisphereLight(0xc8d8ff, 0x111118, 1.25));

    const key = new THREE.DirectionalLight(0xfff8f0, 3.1);
    key.position.set(-2.0, 3.1, 3.0);
    if (!this.lowPower) {
      key.castShadow = true;
      key.shadow.mapSize.set(1024, 1024);
      key.shadow.camera.left = -1.35;
      key.shadow.camera.right = 1.35;
      key.shadow.camera.top = 1.2;
      key.shadow.camera.bottom = -1.2;
      key.shadow.camera.near = 0.1;
      key.shadow.camera.far = 9;
      key.shadow.bias = -0.0005;
      key.shadow.normalBias = 0.012;
    }
    this.scene.add(key);

    const rim = new THREE.DirectionalLight(0x8b5cf6, 2.3);
    rim.position.set(2.5, 1.3, -2.4);
    this.scene.add(rim);

    const fill = new THREE.DirectionalLight(0x7dd3fc, 0.75);
    fill.position.set(-2.6, -0.8, 1.7);
    this.scene.add(fill);
  }

  _initFloor() {
    if (!this.renderer) return;
    this.contact = new THREE.Mesh(
      new THREE.PlaneGeometry(2.4, 1.35),
      new THREE.MeshBasicMaterial({
        map: makeContactTexture(),
        transparent: true,
        opacity: 0.9,
        depthWrite: false,
      })
    );
    this.contact.rotation.x = -Math.PI / 2;
    this.contact.position.set(0, -0.355, 0.02);
    this.contact.renderOrder = 1;
    this.scene.add(this.contact);

    if (!this.lowPower) {
      this.shadowPlane = new THREE.Mesh(
        new THREE.PlaneGeometry(3.4, 3.4),
        new THREE.ShadowMaterial({ color: 0x000000, opacity: 0.38 })
      );
      this.shadowPlane.rotation.x = -Math.PI / 2;
      this.shadowPlane.position.set(0, -0.36, 0.02);
      this.shadowPlane.receiveShadow = true;
      this.scene.add(this.shadowPlane);
    }
  }

  _initEvents() {
    if (!this.renderer) return;
    this._onPointerDown = (e) => {
      if (e.button !== 0) return;
      if (this.triggerHoldEnabled && !this.pointersSuspended && this.loaded) {
        const id = this._pickAt(e.clientX, e.clientY);
        if (id === 'l2' || id === 'r2') {
          this._startTriggerHold(id, e);
          return;
        }
      }
      if (this.stickDragEnabled && !this.pointersSuspended && this.loaded) {
        const id = this._pickAt(e.clientX, e.clientY);
        if (id === 'l3' || id === 'r3') {
          this._startStickDrag(id, e);
          return;
        }
      }
      if (this.pointersSuspended) return;
      this.pointerDown = { x: e.clientX, y: e.clientY };
    };
    this._onPointerUp = (e) => {
      if (this.triggerHold && e.pointerId === this.triggerHold.pointerId) {
        this._endTriggerHold(e);
        return;
      }
      if (this.stickDrag && e.pointerId === this.stickDrag.pointerId) {
        this._endStickDrag(e);
        return;
      }
      if (this.pointersSuspended || !this.pointerDown) return;
      const moved = Math.hypot(e.clientX - this.pointerDown.x, e.clientY - this.pointerDown.y);
      this.pointerDown = null;
      if (!this.pickEnabled || moved > 6 || e.button !== 0) return;
      const id = this._pickAt(e.clientX, e.clientY);
      if (id) this.onPick(id);
    };
    this._onPointerMove = (e) => {
      if (this.triggerHold && e.pointerId === this.triggerHold.pointerId) return;
      if (this.stickDrag && e.pointerId === this.stickDrag.pointerId) {
        this._updateStickDrag(e);
        return;
      }
      if (this.pointersSuspended || !this.pickEnabled || this.pointerDown) return;
      const now = performance.now();
      if (now - this.lastHoverAt < 45) return;
      this.lastHoverAt = now;
      cancelAnimationFrame(this.hoverFrame);
      this.hoverFrame = requestAnimationFrame(() => {
        const id = this._pickAt(e.clientX, e.clientY);
        if (id !== this.hovered) {
          this.hovered = id;
          this.renderer.domElement.style.cursor = id ? 'pointer' : 'grab';
          this.onHover(id);
          this.requestRender();
        }
      });
    };
    this._onPointerLeave = () => {
      if (this.pointersSuspended || this.stickDrag || this.triggerHold) return;
      if (this.hovered) {
        this.hovered = null;
        this.renderer.domElement.style.cursor = 'grab';
        this.onHover(null);
        this.requestRender();
      }
    };
    this._onPointerCancel = (e) => {
      if (this.triggerHold && e.pointerId === this.triggerHold.pointerId) this._endTriggerHold(e);
      else if (this.stickDrag && e.pointerId === this.stickDrag.pointerId) this._endStickDrag(e);
    };
    this._onDoubleClick = () => {
      if (!this.pointersSuspended && !this.stickDrag && !this.triggerHold) this.resetView();
    };
    this._onResize = () => this._resize();
    this._onContextLost = (e) => {
      e.preventDefault();
      this.onError('The graphics context was lost. Reload the window to restore the 3D view.');
    };

    const canvas = this.renderer.domElement;
    canvas.addEventListener('pointerdown', this._onPointerDown);
    canvas.addEventListener('pointerup', this._onPointerUp);
    canvas.addEventListener('pointermove', this._onPointerMove);
    canvas.addEventListener('pointerleave', this._onPointerLeave);
    canvas.addEventListener('pointercancel', this._onPointerCancel);
    canvas.addEventListener('dblclick', this._onDoubleClick);
    canvas.addEventListener('webglcontextlost', this._onContextLost);
    window.addEventListener('resize', this._onResize);

    if (window.ResizeObserver) {
      this._resizeObserver = new ResizeObserver(() => this._resize());
      this._resizeObserver.observe(this.container);
    }
  }

  /* The stick caps are part of one merged body mesh, but the model ships an
     offset highlight copy of each cap (HL_l3 / HL_r3). Reuse that geometry as
     an opaque, pivoted cap so dragging visibly tilts the stick. */
  _setupStickCaps() {
    if (!this.model || !this.anchors?.l3 || !this.anchors?.r3 || this.stickCaps.l3) return;
    for (const id of ['l3', 'r3']) {
      const highlight = this.meshes.get(id);
      if (!highlight) continue;
      const anchor = this.anchors[id].anchor;
      if (!anchor || anchor.length < 3) continue;
      if (!this.stickCapMaterial) {
        this.stickCapMaterial = new THREE.MeshStandardMaterial({
          color: 0xc9c9d4, metalness: 0.12, roughness: 0.6,
        });
      }
      const pivot = new THREE.Object3D();
      pivot.position.set(anchor[0], anchor[1], anchor[2]);
      this.model.add(pivot);
      const cap = new THREE.Mesh(highlight.geometry, this.stickCapMaterial);
      cap.name = `STICK_${id}`;
      cap.position.set(-anchor[0], -anchor[1], -anchor[2]);
      cap.scale.setScalar(1.06);
      cap.visible = false;
      cap.renderOrder = 6;
      pivot.add(cap);
      this.stickCaps[id] = {
        pivot, cap,
        tilt: new THREE.Vector2(),
        target: new THREE.Vector2(),
        releasing: false,
      };
    }
  }

  _setStickCapVisible(id, visible) {
    const cap = this.stickCaps[id];
    if (!cap) return;
    cap.cap.visible = !!visible;
    cap.tilt.set(0, 0);
    cap.target.set(0, 0);
    cap.releasing = false;
    cap.pivot.rotation.set(0, 0, 0);
  }

  _setStickTarget(id, dir) {
    const cap = this.stickCaps[id];
    if (!cap) return;
    const tilt = 0.2;
    if (!dir) {
      cap.target.set(0, 0);
      cap.releasing = true;
    } else {
      cap.target.set(
        dir === 'down' ? tilt : dir === 'up' ? -tilt : 0,
        dir === 'right' ? tilt : dir === 'left' ? -tilt : 0
      );
      cap.releasing = false;
    }
    this.requestRender();
  }

  _startStickDrag(id, e) {
    const canvas = this.renderer.domElement;
    this.stickDrag = {
      id,
      pointerId: e.pointerId,
      startX: e.clientX,
      startY: e.clientY,
      dir: null,
      hadDirection: false,
      warped: false,
      controlsEnabled: this.controls ? this.controls.enabled : false,
    };
    try { canvas.setPointerCapture(e.pointerId); } catch { }
    if (this.controls) this.controls.enabled = false;
    this.pointerDown = null;
    if (this.hovered) {
      this.hovered = null;
      this.onHover(null);
    }
    this._setStickCapVisible(id, true);
    e.preventDefault();
    this.requestRender();
  }

  _updateStickDrag(e) {
    const drag = this.stickDrag;
    if (!drag) return;
    let dx = e.clientX - drag.startX;
    let dy = e.clientY - drag.startY;
    /* A one-off OS cursor warp (for example from a leftover focus transition)
       must not be read as a stick direction; treat it as a new origin for the
       rest of the drag. Stick drags themselves use the chiaki-direct path and
       do not focus the stream or capture the cursor. */
    if (Math.abs(dx) > 120 || Math.abs(dy) > 120) {
      drag.startX = e.clientX;
      drag.startY = e.clientY;
      drag.warped = true;
      dx = 0;
      dy = 0;
    }
    let dir = null;
    if (Math.max(Math.abs(dx), Math.abs(dy)) >= 12) {
      if (Math.abs(dy) >= Math.abs(dx)) dir = dy < 0 ? 'up' : 'down';
      else dir = dx < 0 ? 'left' : 'right';
    }
    if (dir === drag.dir) return;
    drag.dir = dir;
    /* Returning to the centre keeps the last direction held until release;
       only a different direction switches the key. */
    if (!dir) return;
    drag.hadDirection = true;
    this._setStickTarget(drag.id, dir);
    this.onStickDrag({
      stick: drag.id === 'l3' ? 'left' : 'right',
      dir,
      phase: 'change',
    });
    this.requestRender();
  }

  _endStickDrag(e) {
    const drag = this.stickDrag;
    if (!drag) return;
    this.stickDrag = null;
    try { this.renderer.domElement.releasePointerCapture(drag.pointerId); } catch { }
    if (this.controls) this.controls.enabled = drag.controlsEnabled;
    const moved = Math.hypot(e.clientX - drag.startX, e.clientY - drag.startY);
    this._setStickTarget(drag.id, null);
    if (!drag.hadDirection && !drag.warped && moved <= 6) {
      /* A plain click is still the L3 / R3 stick-click button. */
      this.onPick(drag.id);
    } else {
      this.onStickDrag({
        stick: drag.id === 'l3' ? 'left' : 'right',
        dir: drag.hadDirection ? (drag.dir || 'up') : null,
        phase: 'end',
      });
    }
    this.requestRender();
  }

  setStickDragEnabled(enabled) {
    this.stickDragEnabled = !!enabled;
    if (!this.stickDragEnabled && this.stickDrag) {
      this._endStickDrag({
        pointerId: this.stickDrag.pointerId,
        clientX: this.stickDrag.startX,
        clientY: this.stickDrag.startY,
      });
    }
  }

  _startTriggerHold(id, e) {
    const canvas = this.renderer.domElement;
    this.triggerHold = {
      id,
      pointerId: e.pointerId,
      controlsEnabled: this.controls ? this.controls.enabled : false,
    };
    try { canvas.setPointerCapture(e.pointerId); } catch { }
    if (this.controls) this.controls.enabled = false;
    this.pointerDown = null;
    if (this.hovered) {
      this.hovered = null;
      this.onHover(null);
    }
    /* Violet selection stays on for the whole hold; no blue flash. */
    this.setSelected(id);
    e.preventDefault();
    this.onTriggerHold({ trigger: id, phase: 'start' });
    this.requestRender();
  }

  _endTriggerHold(e) {
    const hold = this.triggerHold;
    if (!hold) return;
    this.triggerHold = null;
    try { this.renderer.domElement.releasePointerCapture(hold.pointerId); } catch { }
    if (this.controls) this.controls.enabled = hold.controlsEnabled;
    this.onTriggerHold({ trigger: hold.id, phase: 'end' });
    this.requestRender();
  }

  setTriggerHoldEnabled(enabled) {
    this.triggerHoldEnabled = !!enabled;
    if (!this.triggerHoldEnabled && this.triggerHold) {
      this._endTriggerHold({
        pointerId: this.triggerHold.pointerId,
        clientX: 0,
        clientY: 0,
      });
    }
  }

  _load() {
    if (!this.renderer) return;
    const loader = new GLTFLoader();
    loader.load('./assets/dualsense.glb', (gltf) => {
      this._setupModel(gltf.scene);
      this._setupStickCaps();
      this.loaded = true;
      this.onLoadState('ready');
      this.onReady();
      this.requestRender();
    }, (event) => {
      if (event && event.total) this.onProgress(Math.min(1, event.loaded / event.total));
      else if (event && event.loaded) this.onProgress(-1);
    }, (err) => {
      this.onError('The controller model could not be loaded. Try reopening the app.', err);
    });

    fetch('./js/buttons.json').then(r => r.ok ? r.json() : Promise.reject(new Error('HTTP ' + r.status)))
      .then(data => {
        this.anchors = data.buttons || {};
        this._setupStickCaps();
        this.requestRender();
      })
      .catch(() => { this.anchors = {}; });
  }

  _setupModel(model) {
    this.model = model;
    const box = new THREE.Box3().setFromObject(model);
    const size = box.getSize(new THREE.Vector3());
    const center = box.getCenter(new THREE.Vector3());
    const scale = 1 / size.x;
    model.scale.setScalar(scale);
    model.position.set(-center.x * scale, -center.y * scale, -center.z * scale);

    this.materials = {
      hover: makeGlowMaterial(0x8b5cf6, 0.30, 0.65),
      selected: makeGlowMaterial(0xa78bfa, 0.72, 1.30),
      flash: makeGlowMaterial(0x67e8f9, 0.70, 1.25),
    };

    model.traverse((o) => {
      if (!o.isMesh) return;
      if (o.name.startsWith('HL_')) {
        const id = o.name.slice(3);
        o.castShadow = false;
        o.receiveShadow = false;
        o.visible = false;
        o.frustumCulled = false;
        o.renderOrder = 5;
        o.material = this.materials.hover;
        this.meshes.set(id, o);
        return;
      }
      o.castShadow = !this.lowPower;
      o.receiveShadow = !this.lowPower;
      if (o.material) {
        o.material = o.material.clone();
        o.material.envMapIntensity = 0.9;
        if (typeof o.material.metalness === 'number') o.material.metalness = Math.min(o.material.metalness, 0.16);
        if (typeof o.material.roughness === 'number') o.material.roughness = Math.max(o.material.roughness, 0.58);
        if (typeof o.material.emissiveIntensity === 'number') o.material.emissiveIntensity = Math.min(o.material.emissiveIntensity, 1.15);
        for (const key of ['map', 'normalMap', 'roughnessMap', 'metalnessMap']) {
          if (o.material[key]) o.material[key].anisotropy = Math.min(4, this.renderer.capabilities.getMaxAnisotropy());
        }
        this.bodyMeshes.push(o);
      }
    });
    this.pickables = this.bodyMeshes;
    this.scene.add(model);
    this.applyTheme();
    this._updateAnchorWorld();
    this._frameInitial();
    this.onLoadState('ready');
  }

  _updateAnchorWorld() {
    if (!this.model) return;
    this.model.updateMatrixWorld(true);
  }

  _frameInitial() {
    const aspect = this._aspect();
    const target = new THREE.Vector3(...VIEWS.front.target);
    const pos = new THREE.Vector3(...VIEWS.front.pos);
    if (aspect < 1.45) pos.sub(target).multiplyScalar(1.14).add(target);
    this.camera.position.copy(pos);
    this.controls.target.copy(target);
    this.controls.update();
    this._resize();
    this.requestRender();
  }

  _aspect() {
    const r = this.container.getBoundingClientRect();
    return r.width > 0 && r.height > 0 ? r.width / r.height : 1.7;
  }

  _resize() {
    if (!this.renderer || !this.camera) return;
    const rect = this.container.getBoundingClientRect();
    const w = Math.max(2, Math.floor(rect.width));
    const h = Math.max(2, Math.floor(rect.height));
    this.camera.aspect = w / h;
    this.camera.updateProjectionMatrix();
    this.renderer.setSize(w, h, false);
    this.requestRender();
  }

  requestRender() {
    if (!this.renderer) return;
    this.renderRequested = true;
    if (!this.running && this.active) {
      this.running = true;
      this._lastFrame = performance.now();
      requestAnimationFrame(this._tick);
    }
  }

  _tick = (now) => {
    if (!this.running) return;
    if (!this.active) { this.running = false; return; }
    const changed = this.controls ? this.controls.update() : false;
    if (this.tween) this._updateTween(now);
    let pulse = false;
    const t = now / 1000;
    for (const [id, until] of this.flashUntil) {
      if (now >= until) {
        this.flashUntil.delete(id);
        this._applyState(id);
      } else {
        pulse = true;
      }
    }
    if (pulse) {
      const value = 0.5 + 0.5 * Math.sin(t * 12);
      for (const mat of Object.values(this.materials)) mat.uniforms.uPulse.value = value;
      this.renderRequested = true;
    }
    for (const cap of Object.values(this.stickCaps)) {
      if (!cap.cap.visible) continue;
      const dx = cap.target.x - cap.tilt.x;
      const dy = cap.target.y - cap.tilt.y;
      if (Math.abs(dx) > 0.001 || Math.abs(dy) > 0.001) {
        cap.tilt.x += dx * 0.32;
        cap.tilt.y += dy * 0.32;
        cap.pivot.rotation.set(cap.tilt.x, cap.tilt.y, 0);
        this.renderRequested = true;
      }
      if (cap.releasing && Math.abs(cap.target.x - cap.tilt.x) < 0.012 &&
          Math.abs(cap.target.y - cap.tilt.y) < 0.012) {
        cap.cap.visible = false;
        cap.releasing = false;
        cap.tilt.set(0, 0);
        cap.pivot.rotation.set(0, 0, 0);
        this.renderRequested = true;
      }
    }
    if (this.renderRequested || changed || this.tween || this.controls?.autoRotate) {
      this.renderer.render(this.scene, this.camera);
      this.renderRequested = false;
      this.onRender();
    }
    if (this.tween || pulse || this.controls?.autoRotate || changed || this.renderRequested) {
      requestAnimationFrame(this._tick);
    } else {
      this.running = false;
    }
  };

  _updateTween(now) {
    const t = Math.min(1, (now - this.tween.start) / this.tween.duration);
    const k = easeOutCubic(t);
    this.camera.position.lerpVectors(this.tween.fromPos, this.tween.toPos, k);
    this.controls.target.lerpVectors(this.tween.fromTarget, this.tween.toTarget, k);
    this.camera.updateProjectionMatrix();
    if (t >= 1) {
      this.tween = null;
      this.controls.enabled = true;
      this.controls.update();
    }
  }

  cancelTween() {
    if (!this.tween) return;
    this.tween = null;
    this.controls.enabled = true;
  }

  _pickAt(clientX, clientY) {
    if (!this.model) return null;
    const rect = this.renderer.domElement.getBoundingClientRect();
    this.pointer.x = ((clientX - rect.left) / rect.width) * 2 - 1;
    this.pointer.y = -((clientY - rect.top) / rect.height) * 2 + 1;
    this.raycaster.setFromCamera(this.pointer, this.camera);

    const highlights = [...this.meshes.values()];
    const hlHits = this.raycaster.intersectObjects(highlights, false);
    if (!hlHits.length) return null;
    const bodyHits = this.raycaster.intersectObjects(this.bodyMeshes, false);
    const hl = hlHits[0];
    if (bodyHits.length && hl.distance > bodyHits[0].distance + 0.025) return null;
    return hl.object.name.slice(3);
  }

  _applyState(id) {
    const mesh = this.meshes.get(id);
    if (!mesh) return;
    const flash = this.flashUntil.has(id) && performance.now() < this.flashUntil.get(id);
    if (flash) {
      mesh.visible = true;
      mesh.material = this.materials.flash;
    } else if (id === this.selected) {
      mesh.visible = true;
      mesh.material = this.materials.selected;
    } else if (this.hoverHighlightEnabled && id === this.hovered) {
      mesh.visible = true;
      mesh.material = this.materials.hover;
    } else {
      mesh.visible = false;
    }
  }

  setHovered(id) {
    this.hovered = id;
    for (const key of this.meshes.keys()) this._applyState(key);
    if (this.renderer && !this.pointersSuspended) this.renderer.domElement.style.cursor = id ? 'pointer' : 'grab';
    this.requestRender();
  }

  /* Test Send keeps picking/cursor feedback but suppresses the hover glow so
     moving the mouse over another key cannot light it up. */
  setHoverHighlightEnabled(enabled) {
    const next = !!enabled;
    if (this.hoverHighlightEnabled === next) return;
    this.hoverHighlightEnabled = next;
    for (const key of this.meshes.keys()) this._applyState(key);
    this.requestRender();
  }

  setSelected(id) {
    this.selected = id;
    /* A new selection owns the highlight: drop any older flash so a previous
       button cannot keep glowing after another one is pressed. */
    this.flashUntil.clear();
    for (const key of this.meshes.keys()) this._applyState(key);
    this.requestRender();
  }

  setPickEnabled(enabled) {
    this.pickEnabled = !!enabled;
    if (!this.pickEnabled) this.setHovered(null);
    if (this.renderer && !this.pointersSuspended) {
      this.renderer.domElement.style.cursor = this.pickEnabled ? 'grab' : 'default';
    }
  }

  /* A test send briefly moves focus to the stream, and MyInput recenters the
     OS pointer to the stream window. Swallow the synthetic pointer events so
     that teleport cannot orbit, hover, or pick another control on the model. */
  setPointersSuspended(suspended) {
    const next = !!suspended;
    if (this.pointersSuspended === next) return;
    this.pointersSuspended = next;
    if (next) {
      this.pointerDown = null;
      cancelAnimationFrame(this.hoverFrame);
      this.hoverFrame = 0;
      if (this.hovered) {
        this.hovered = null;
        this.onHover(null);
      }
      if (this.controls) {
        this.suspendedControlsEnabled = this.controls.enabled;
        this.controls.enabled = false;
      }
    } else {
      if (this.controls && this.suspendedControlsEnabled) this.controls.enabled = true;
      this.suspendedControlsEnabled = false;
    }
    if (this.renderer) {
      this.renderer.domElement.style.cursor = next || !this.pickEnabled ? 'default' : (this.hovered ? 'pointer' : 'grab');
    }
    this.requestRender();
  }

  flash(id, ms = 720) {
    if (!this.meshes.has(id)) return;
    /* Only one key may flash at a time. Retire every older flash first. */
    for (const key of Array.from(this.flashUntil.keys())) {
      if (key === id) continue;
      this.flashUntil.delete(key);
      this._applyState(key);
    }
    this.flashUntil.set(id, performance.now() + ms);
    this._applyState(id);
    this.requestRender();
  }

  setTheme(themeId) {
    this.theme = themeId || 'midnight';
    this.applyTheme();
    this.requestRender();
  }

  applyTheme() {
    if (!this.model) return;
    const themes = {
      midnight: { body: '#343440', buttons: '#c9c9d4' },
      classic: { body: '#e7e7ea', buttons: '#f5f5f8' },
      nebula: { body: '#3b2d5c', buttons: '#ded3ff' },
    };
    const t = themes[this.theme] || themes.midnight;
    const body = new THREE.Color(t.body);
    const buttons = new THREE.Color(t.buttons);
    if (this.stickCapMaterial) this.stickCapMaterial.color.copy(buttons);
    this.model.traverse((o) => {
      if (!o.isMesh || o.name.startsWith('HL_') || !o.material?.color) return;
      const name = o.material.name || '';
      if (name.includes('1001')) o.material.color.copy(buttons);
      else o.material.color.copy(body);
      o.material.needsUpdate = true;
    });
  }

  setAutoRotate(on) {
    this.autoRotate = !!on;
    if (this.controls) this.controls.autoRotate = this.autoRotate;
    this.requestRender();
  }

  setView(name) {
    if (!this.renderer) return;
    const view = VIEWS[name] || VIEWS.front;
    const target = new THREE.Vector3(...view.target);
    const pos = new THREE.Vector3(...view.pos);
    const aspect = this._aspect();
    if (aspect < 1.45) {
      pos.sub(target).multiplyScalar(1.16).add(target);
    }
    this.controls.enabled = false;
    this.tween = {
      start: performance.now(),
      duration: 480,
      fromPos: this.camera.position.clone(),
      toPos: pos,
      fromTarget: this.controls.target.clone(),
      toTarget: target,
    };
    this.requestRender();
  }

  resetView() {
    this.setView('front');
  }

  setActive(active) {
    this.active = !!active;
    if (active) {
      this._resize();
      this.requestRender();
    }
  }

  getAnchorScreen(id) {
    if (!this.model || !this.anchors[id]) return null;
    const a = this.anchors[id];
    const point = new THREE.Vector3(a.anchor[0], a.anchor[1], a.anchor[2]);
    this.model.localToWorld(point);
    const projected = point.clone().project(this.camera);
    const rect = this.container.getBoundingClientRect();
    const x = (projected.x * 0.5 + 0.5) * rect.width;
    const y = (-projected.y * 0.5 + 0.5) * rect.height;
    const normal = new THREE.Vector3(
      id === 'touchpad' ? 0 : a.normal[0],
      id === 'touchpad' ? 0 : a.normal[1],
      id === 'touchpad' ? 1 : a.normal[2]
    ).transformDirection(this.model.matrixWorld).normalize();
    const camDir = this.camera.position.clone().sub(point).normalize();
    const facing = normal.dot(camDir);
    return {
      x, y,
      z: projected.z,
      visible: projected.z < 1 && x > -40 && y > -40 && x < rect.width + 40 && y < rect.height + 40,
      facing,
      width: rect.width,
      height: rect.height,
    };
  }

  dispose() {
    window.removeEventListener('resize', this._onResize);
    if (this._resizeObserver) this._resizeObserver.disconnect();
    if (this.renderer) {
      this.renderer.domElement.removeEventListener('pointerdown', this._onPointerDown);
      this.renderer.domElement.removeEventListener('pointerup', this._onPointerUp);
      this.renderer.domElement.removeEventListener('pointermove', this._onPointerMove);
      this.renderer.domElement.removeEventListener('pointerleave', this._onPointerLeave);
      this.renderer.domElement.removeEventListener('pointercancel', this._onPointerCancel);
      this.renderer.domElement.removeEventListener('dblclick', this._onDoubleClick);
      this.renderer.domElement.removeEventListener('webglcontextlost', this._onContextLost);
      this.renderer.dispose();
    }
  }
}
