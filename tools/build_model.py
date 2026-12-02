#!/usr/bin/env python3
"""
Build a compact, self-contained GLB of the DualSense controller from the
supplied COLLADA model + PBR texture set.

- Parses model.dae (geometry only; materials are supplied separately)
- Resizes 4096px source textures to sane sizes
- Packs separate metallic/roughness maps into a glTF metallicRoughness map
- Writes a single .glb with embedded JPEG textures (no external files)
"""
from __future__ import annotations

import argparse
import io
import json
import os
import struct
import sys
import xml.etree.ElementTree as ET
from pathlib import Path

from PIL import Image

NS = {"c": "http://www.collada.org/2005/11/COLLADASchema"}

ROOT = Path(__file__).resolve().parents[1]
SRC = ROOT.parent / "playstation-5-dualsense"
DAE = SRC / "source" / "model" / "model.dae"
TEX = SRC / "textures"
OUT = ROOT / "web" / "assets" / "dualsense.glb"


def floats(text: str) -> list[float]:
    return [float(x) for x in text.split()]


def ints(text: str) -> list[int]:
    return [int(x) for x in text.split()]


def load_image(name: str) -> Image.Image:
    im = Image.open(TEX / name)
    if im.mode not in ("RGB", "L", "RGBA"):
        im = im.convert("RGB")
    return im


def resize(im: Image.Image, size: int) -> Image.Image:
    if im.size == (size, size):
        return im
    return im.resize((size, size), Image.Resampling.LANCZOS)


def jpeg_bytes(im: Image.Image, quality: int = 90) -> bytes:
    buf = io.BytesIO()
    if im.mode not in ("RGB", "L"):
        im = im.convert("RGB")
    im.save(buf, format="JPEG", quality=quality, optimize=True, progressive=False)
    return buf.getvalue()


def png_bytes(im: Image.Image) -> bytes:
    buf = io.BytesIO()
    im.save(buf, format="PNG", optimize=True)
    return buf.getvalue()


def make_mr(roughness_name: str, metallic_name: str, size: int) -> Image.Image:
    rough = resize(load_image(roughness_name).convert("L"), size)
    metal = resize(load_image(metallic_name).convert("L"), size)
    mr = Image.new("RGB", (size, size))
    # glTF: G = roughness, B = metallic, R = ambient occlusion (unused -> white)
    mr.putdata(
        [
            (255, r, m)
            for r, m in zip(rough.getdata(), metal.getdata())
        ]
    )
    return mr


def build_textures(alpha: bool) -> dict[str, dict]:
    """Returns material name -> {base, normal, mr, emissive?} bytes + info."""
    specs = {
        "1001": dict(albedo=("1001_albedo.jpeg", 2048, 90), normal=("1001_normal.png", 1024, 88), mr=("1001_roughness.jpeg", "1001_metallic.jpeg", 512)),
        "1002": dict(albedo=("1002_albedo.jpeg", 1024, 90), normal=("1002_normal.png", 512, 88), mr=("1002_roughness.jpeg", "1002_metallic.jpeg", 512)),
        "1011": dict(albedo=("1011_albedo.jpeg", 1024, 90), normal=("1011_normal.png", 512, 88), mr=("1011_roughness.jpeg", "1011_metallic.jpeg", 512), emissive=("1011_emissive.jpeg", 512, 90)),
    }
    out: dict[str, dict] = {}
    for name, spec in specs.items():
        albedo_file, albedo_size, albedo_q = spec["albedo"]
        albedo = resize(load_image(albedo_file), albedo_size)
        if alpha:
            opacity_file = f"{name}_opacity.jpeg"
            if (TEX / opacity_file).exists():
                opacity = resize(load_image(opacity_file).convert("L"), albedo_size)
                rgba = albedo.convert("RGBA")
                rgba.putalpha(opacity)
                base_bytes = png_bytes(rgba)
                base_mime = "image/png"
            else:
                base_bytes = jpeg_bytes(albedo, albedo_q)
                base_mime = "image/jpeg"
        else:
            base_bytes = jpeg_bytes(albedo, albedo_q)
            base_mime = "image/jpeg"

        normal_file, normal_size, normal_q = spec["normal"]
        normal = resize(load_image(normal_file), normal_size)
        mr = make_mr(spec["mr"][0], spec["mr"][1], spec["mr"][2])

        entry = {
            "base": base_bytes,
            "base_mime": base_mime,
            "normal": jpeg_bytes(normal, normal_q),
            "mr": jpeg_bytes(mr, 90),
            "emissive": None,
        }
        if "emissive" in spec:
            em_file, em_size, em_q = spec["emissive"]
            entry["emissive"] = jpeg_bytes(resize(load_image(em_file), em_size), em_q)
        out[name] = entry
        print(
            f"  {name}: base {len(base_bytes)/1024:.0f} KB, normal {len(entry['normal'])/1024:.0f} KB, "
            f"MR {len(entry['mr'])/1024:.0f} KB"
            + (f", emissive {len(entry['emissive'])/1024:.0f} KB" if entry["emissive"] else "")
        )
    return out


def parse_geometry(geom: ET.Element) -> dict:
    mesh = geom.find("c:mesh", NS)
    assert mesh is not None

    def source_floats(source_id: str) -> list[float]:
        src = mesh.find(f"c:source[@id='{source_id}']", NS)
        if src is None:
            raise RuntimeError(f"missing source {source_id}")
        fa = src.find("c:float_array", NS)
        return floats(fa.text) if fa is not None and fa.text else []

    vertices = mesh.find("c:vertices", NS)
    pos_src = vertices.find("c:input[@semantic='POSITION']", NS).get("source").lstrip("#")
    positions = source_floats(pos_src)
    normals = source_floats(f"{geom.get('id')}-normals")
    texcoords = source_floats(f"{geom.get('id')}-tex0")

    poly = mesh.find("c:polylist", NS)
    assert poly is not None
    p = poly.find("c:p", NS)
    indices = ints(p.text) if p is not None and p.text else []

    return {
        "positions": positions,
        "normals": normals,
        "texcoords": texcoords,
        "indices": indices,
    }


class UnionFind:
    def __init__(self, n: int):
        self.parent = list(range(n))

    def find(self, x: int) -> int:
        p = self.parent
        while p[x] != x:
            p[x] = p[p[x]]
            x = p[x]
        return x

    def union(self, a: int, b: int) -> None:
        ra, rb = self.find(a), self.find(b)
        if ra != rb:
            self.parent[rb] = ra


def compute_components(pos: list[float], indices: list[int]) -> list[dict]:
    """Split a triangle soup into connected components (welding by position)."""
    n = len(pos) // 3
    keymap: dict[tuple, int] = {}
    canon = [0] * n
    for i in range(n):
        key = (round(pos[3 * i], 4), round(pos[3 * i + 1], 4), round(pos[3 * i + 2], 4))
        if key not in keymap:
            keymap[key] = i
        canon[i] = keymap[key]

    uf = UnionFind(n)
    for t in range(0, len(indices), 3):
        a, b, c = canon[indices[t]], canon[indices[t + 1]], canon[indices[t + 2]]
        uf.union(a, b)
        uf.union(b, c)

    groups: dict[int, list[int]] = {}
    for t in range(0, len(indices), 3):
        groups.setdefault(uf.find(canon[indices[t]]), []).append(t)

    comps = []
    for root, tris in groups.items():
        vids = set()
        for t in tris:
            vids.update((indices[t], indices[t + 1], indices[t + 2]))
        xs = [pos[3 * v] for v in vids]
        ys = [pos[3 * v + 1] for v in vids]
        zs = [pos[3 * v + 2] for v in vids]
        comps.append(
            {
                "tris": tris,
                "centroid": (sum(xs) / len(xs), sum(ys) / len(ys), sum(zs) / len(zs)),
                "bounds": (min(xs), max(xs), min(ys), max(ys), min(zs), max(zs)),
                "vids": vids,
            }
        )
    return comps


# Button highlights are built from exact connected components of the source mesh.
# Each entry: button id -> (source geometry, [expected component centroids], [tri counts])
# The centroids come from the actual asset (see tools analysis). Matching is by
# nearest centroid so small exporter differences do not break the build.
BUTTON_COMPONENTS = {
    "dpad_up": ("meshId1", [(-0.620, 0.372, 0.288), (-0.621, 0.373, 0.283)]),
    "dpad_down": ("meshId1", [(-0.626, 0.180, 0.288), (-0.626, 0.180, 0.283)]),
    "dpad_left": ("meshId1", [(-0.719, 0.280, 0.288), (-0.720, 0.279, 0.283)]),
    "dpad_right": ("meshId1", [(-0.528, 0.274, 0.288), (-0.527, 0.274, 0.283)]),
    "triangle": ("meshId1", [(0.622, 0.423, 0.309), (0.623, 0.423, 0.299)]),
    "cross": ("meshId1", [(0.623, 0.129, 0.299), (0.623, 0.129, 0.289)]),
    "square": ("meshId1", [(0.476, 0.276, 0.315), (0.477, 0.276, 0.305)]),
    "circle": ("meshId1", [(0.771, 0.276, 0.298), (0.770, 0.276, 0.288)]),
    "l1": ("meshId1", [(-0.623, 0.590, 0.076)]),
    "r1": ("meshId1", [(0.623, 0.590, 0.076)]),
    "l2": ("meshId1", [(-0.605, 0.572, -0.107)]),
    "r2": ("meshId1", [(0.605, 0.572, -0.107)]),
    "l3": ("meshId1", [(-0.317, -0.001, 0.367), (-0.316, -0.001, 0.301)]),
    "r3": ("meshId1", [(0.317, -0.001, 0.367), (0.316, -0.001, 0.301)]),
    "create": ("meshId1", [(-0.467, 0.496, 0.301)]),
    "options": ("meshId1", [(0.467, 0.496, 0.301)]),
    "ps": ("meshId1", [(0.004, 0.023, 0.267), (0.027, -0.008, 0.259), (-0.033, -0.007, 0.260), (-0.001, 0.010, 0.256)]),
    "touchpad": ("meshId0", [(0.000, 0.474, 0.265)]),
}


def collect_highlight_components(geom_data: dict[str, dict], components: dict[str, list[dict]]) -> dict[str, dict]:
    out: dict[str, dict] = {}
    for button, (geom_id, expected) in BUTTON_COMPONENTS.items():
        comps = components[geom_id]
        chosen = []
        for ex in expected:
            best = min(
                comps,
                key=lambda c: (c["centroid"][0] - ex[0]) ** 2 + (c["centroid"][1] - ex[1]) ** 2 + (c["centroid"][2] - ex[2]) ** 2,
            )
            d = ((best["centroid"][0] - ex[0]) ** 2 + (best["centroid"][1] - ex[1]) ** 2 + (best["centroid"][2] - ex[2]) ** 2) ** 0.5
            if d > 0.03:
                raise RuntimeError(f"component match for {button} too far: {d:.4f}")
            if best not in chosen:
                chosen.append(best)
        indices = []
        for c in chosen:
            for t in c["tris"]:
                src_idx = geom_data[geom_id]["indices"]
                indices.extend((src_idx[t], src_idx[t + 1], src_idx[t + 2]))
        # average anchor + normal from the component vertices
        nrm = geom_data[geom_id]["normals"]
        vids = set()
        for c in chosen:
            vids.update(c["vids"])
        ax = sum(geom_data[geom_id]["positions"][3 * v] for v in vids) / len(vids)
        ay = sum(geom_data[geom_id]["positions"][3 * v + 1] for v in vids) / len(vids)
        az = sum(geom_data[geom_id]["positions"][3 * v + 2] for v in vids) / len(vids)
        nx = sum(nrm[3 * v] for v in vids)
        ny = sum(nrm[3 * v + 1] for v in vids)
        nz = sum(nrm[3 * v + 2] for v in vids)
        ln = (nx * nx + ny * ny + nz * nz) ** 0.5 or 1.0
        out[button] = {
            "geom": geom_id,
            "indices": indices,
            "anchor": [ax, ay, az],
            "normal": [nx / ln, ny / ln, nz / ln],
            "tris": len(indices) // 3,
            "components": len(chosen),
        }
        print(f"  HL {button:10s} {len(indices)//3:6d} tris  anchor=({ax:+.3f},{ay:+.3f},{az:+.3f})  n=({nx/ln:+.2f},{ny/ln:+.2f},{nz/ln:+.2f})")
    return out



def pad4(data: bytes, fill: bytes = b"\x00") -> bytes:
    n = (-len(data)) % 4
    return data + fill * n


class GlbBuilder:
    def __init__(self):
        self.bin = bytearray()
        self.buffer_views: list[dict] = []
        self.accessors: list[dict] = []
        self.images: list[dict] = []
        self.textures: list[dict] = []
        self.materials: list[dict] = []
        self.meshes: list[dict] = []
        self.nodes: list[dict] = []
        self.samplers = [{"magFilter": 9729, "minFilter": 9987, "wrapS": 33071, "wrapT": 33071}]

    def add_view(self, data: bytes, target: int | None = None) -> int:
        self.bin += b"\x00" * ((-len(self.bin)) % 4)
        offset = len(self.bin)
        self.bin += data
        view = {"buffer": 0, "byteOffset": offset, "byteLength": len(data)}
        if target is not None:
            view["target"] = target
        self.buffer_views.append(view)
        return len(self.buffer_views) - 1

    def add_accessor(self, view: int, component_type: int, count: int, acc_type: str, *, minv=None, maxv=None, normalized=False) -> int:
        acc = {
            "bufferView": view,
            "componentType": component_type,
            "count": count,
            "type": acc_type,
        }
        if minv is not None:
            acc["min"] = minv
        if maxv is not None:
            acc["max"] = maxv
        if normalized:
            acc["normalized"] = True
        self.accessors.append(acc)
        return len(self.accessors) - 1

    def add_image(self, data: bytes, mime: str) -> int:
        view = self.add_view(data)
        self.images.append({"bufferView": view, "mimeType": mime})
        return len(self.images) - 1

    def add_texture(self, image: int) -> int:
        self.textures.append({"sampler": 0, "source": image})
        return len(self.textures) - 1


def make_glb(alpha: bool) -> tuple[bytes, dict]:
    print("Packing textures...")
    textures = build_textures(alpha)

    print("Parsing geometry...")
    tree = ET.parse(DAE)
    root = tree.getroot()
    geoms = {g.get("id"): g for g in root.findall(".//c:library_geometries/c:geometry", NS)}

    # DAE instance order -> material
    material_for_geom = {"meshId0": "1011", "meshId1": "1001", "meshId2": "1002"}

    b = GlbBuilder()

    # Textures first (so material indices are stable)
    tex_indices: dict[str, dict[str, int]] = {}
    for name, t in textures.items():
        base_img = b.add_image(t["base"], t["base_mime"])
        normal_img = b.add_image(t["normal"], "image/jpeg")
        mr_img = b.add_image(t["mr"], "image/jpeg")
        entry = {
            "base": b.add_texture(base_img),
            "normal": b.add_texture(normal_img),
            "mr": b.add_texture(mr_img),
        }
        if t["emissive"]:
            entry["emissive"] = b.add_texture(b.add_image(t["emissive"], "image/jpeg"))
        tex_indices[name] = entry

    material_index: dict[str, int] = {}
    for name in ("1001", "1002", "1011"):
        ti = tex_indices[name]
        mat = {
            "name": f"DualSense_{name}",
            "pbrMetallicRoughness": {
                "baseColorTexture": {"index": ti["base"]},
                "metallicRoughnessTexture": {"index": ti["mr"]},
                "metallicFactor": 1.0,
                "roughnessFactor": 1.0,
            },
            "normalTexture": {"index": ti["normal"], "scale": 1.0},
            "alphaMode": "MASK" if alpha else "OPAQUE",
        }
        if alpha:
            mat["alphaCutoff"] = 0.5
        if "emissive" in ti:
            mat["emissiveTexture"] = {"index": ti["emissive"]}
            mat["emissiveFactor"] = [1.0, 1.0, 1.0]
        material_index[name] = len(b.materials)
        b.materials.append(mat)

    primitives = []
    total_verts = 0
    total_tris = 0
    bounds = {"min": [1e9, 1e9, 1e9], "max": [-1e9, -1e9, -1e9]}
    geom_data: dict[str, dict] = {}
    geom_acc: dict[str, dict] = {}
    for geom_id, material in material_for_geom.items():
        g = parse_geometry(geoms[geom_id])
        geom_data[geom_id] = g
        pos = g["positions"]
        nrm = g["normals"]
        uv = g["texcoords"]
        idx = g["indices"]
        vcount = len(pos) // 3
        total_verts += vcount
        total_tris += len(idx) // 3
        for i in range(0, len(pos), 3):
            for k in range(3):
                bounds["min"][k] = min(bounds["min"][k], pos[i + k])
                bounds["max"][k] = max(bounds["max"][k], pos[i + k])

        # UV sanity: COLLADA uses a bottom-left texture origin, glTF uses
        # top-left, so flip V while exporting.
        flipped_uv = [v for i in range(0, len(uv), 2) for v in (uv[i], 1.0 - uv[i + 1])]
        pos_data = struct.pack("<%df" % len(pos), *pos)
        nrm_data = struct.pack("<%df" % len(nrm), *nrm)
        uv_data = struct.pack("<%df" % len(flipped_uv), *flipped_uv)

        pos_view = b.add_view(pos_data, 34962)
        nrm_view = b.add_view(nrm_data, 34962)
        uv_view = b.add_view(uv_data, 34962)

        pos_acc = b.add_accessor(
            pos_view, 5126, vcount, "VEC3",
            minv=[bounds["min"][0], bounds["min"][1], bounds["min"][2]],
            maxv=[bounds["max"][0], bounds["max"][1], bounds["max"][2]],
        )
        nrm_acc = b.add_accessor(nrm_view, 5126, vcount, "VEC3")
        uv_acc = b.add_accessor(uv_view, 5126, vcount, "VEC2")

        if vcount < 65536:
            idx_data = struct.pack("<%dH" % len(idx), *idx)
            idx_view = b.add_view(idx_data, 34963)
            idx_acc = b.add_accessor(idx_view, 5123, len(idx), "SCALAR")
        else:
            idx_data = struct.pack("<%dI" % len(idx), *idx)
            idx_view = b.add_view(idx_data, 34963)
            idx_acc = b.add_accessor(idx_view, 5125, len(idx), "SCALAR")

        primitives.append(
            {
                "attributes": {"POSITION": pos_acc, "NORMAL": nrm_acc, "TEXCOORD_0": uv_acc},
                "indices": idx_acc,
                "material": material_index[material],
            }
        )
        geom_acc[geom_id] = {"pos": pos_acc, "nrm": nrm_acc, "vcount": vcount}
        print(f"  {geom_id} -> {material}: {vcount} verts, {len(idx)//3} tris")

    print("Finding button components...")
    components = {gid: compute_components(g["positions"], g["indices"]) for gid, g in geom_data.items()}
    highlights = collect_highlight_components(geom_data, components)

    # Highlight material (viewer replaces it with a custom glow shader)
    hl_mat = {
        "name": "DualSense_Highlight",
        "pbrMetallicRoughness": {
            "baseColorFactor": [0.545, 0.361, 0.965, 0.55],
            "metallicFactor": 0.0,
            "roughnessFactor": 1.0,
        },
        "emissiveFactor": [0.545, 0.361, 0.965],
        "alphaMode": "BLEND",
        "doubleSided": False,
    }
    hl_mat_index = len(b.materials)
    b.materials.append(hl_mat)

    highlight_nodes = []
    for button, h in highlights.items():
        indices = h["indices"]
        acc = geom_acc[h["geom"]]
        if acc["vcount"] < 65536:
            data = struct.pack("<%dH" % len(indices), *indices)
            comp_type = 5123
        else:
            data = struct.pack("<%dI" % len(indices), *indices)
            comp_type = 5125
        view = b.add_view(data, 34963)
        idx_acc = b.add_accessor(view, comp_type, len(indices), "SCALAR")
        mesh_index = len(b.meshes)
        b.meshes.append(
            {
                "name": f"HL_{button}",
                "primitives": [
                    {
                        "attributes": {"POSITION": acc["pos"], "NORMAL": acc["nrm"]},
                        "indices": idx_acc,
                        "material": hl_mat_index,
                    }
                ],
            }
        )
        node_index = len(b.nodes)
        b.nodes.append({"name": f"HL_{button}", "mesh": mesh_index})
        highlight_nodes.append(node_index)

    b.meshes.append({"name": "DualSense", "primitives": primitives})
    main_node = len(b.nodes)
    b.nodes.append({"name": "DualSense", "mesh": len(b.meshes) - 1})
    # Model faces +Z; keep identity transform.
    gltf = {
        "asset": {"version": "2.0", "generator": "DualSense Studio asset pipeline"},
        "scene": 0,
        "scenes": [{"nodes": [main_node] + highlight_nodes}],
        "nodes": b.nodes,
        "meshes": b.meshes,
        "materials": b.materials,
        "textures": b.textures,
        "images": b.images,
        "samplers": b.samplers,
        "accessors": b.accessors,
        "bufferViews": b.buffer_views,
        "buffers": [{"byteLength": len(b.bin)}],
    }
    if any("emissiveTexture" in m for m in b.materials):
        gltf["extensionsUsed"] = ["KHR_materials_emissive_strength"]
        for m in b.materials:
            if "emissiveTexture" in m:
                m["extensions"] = {"KHR_materials_emissive_strength": {"emissiveStrength": 1.6}}

    json_bytes = pad4(json.dumps(gltf, separators=(",", ":")).encode("utf-8"), b" ")
    bin_bytes = pad4(bytes(b.bin), b"\x00")
    total = 12 + 8 + len(json_bytes) + 8 + len(bin_bytes)
    glb = (
        struct.pack("<III", 0x46546C67, 2, total)
        + struct.pack("<II", len(json_bytes), 0x4E4F534A)
        + json_bytes
        + struct.pack("<II", len(bin_bytes), 0x004E4942)
        + bin_bytes
    )
    stats = {
        "bytes": len(glb),
        "vertices": total_verts,
        "triangles": total_tris,
        "bounds": bounds,
        "materials": len(b.materials),
        "textures": len(b.textures),
        "highlights": len(highlights),
    }
    return glb, stats, highlights


def main() -> int:
    ap = argparse.ArgumentParser()
    ap.add_argument("--alpha", action="store_true", help="include opacity as alpha cutout (larger)")
    ap.add_argument("--out", default=str(OUT))
    args = ap.parse_args()

    glb, stats, highlights = make_glb(args.alpha)
    out = Path(args.out)
    out.parent.mkdir(parents=True, exist_ok=True)
    out.write_bytes(glb)

    meta = {
        "model": {
            "bounds": stats["bounds"],
            "triangles": stats["triangles"],
            "vertices": stats["vertices"],
        },
        "buttons": {
            button: {
                "anchor": h["anchor"],
                "normal": h["normal"],
                "triangles": h["tris"],
            }
            for button, h in highlights.items()
        },
    }
    meta_path = out.parent.parent / "js" / "buttons.json"
    meta_path.write_text(json.dumps(meta, indent=2), encoding="utf-8")

    print("\nWrote", out)
    print("Wrote", meta_path)
    print(json.dumps(stats, indent=2))
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
