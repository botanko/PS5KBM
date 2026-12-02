# PS5KBM

**Play PS5 games with a keyboard and mouse on Windows.**

PS5KBM is a free, open-source Windows app that turns keyboard and mouse input into a virtual DualSense controller for PS5 Remote Play. No capture card, console modification, or extra hardware.

[**Download for Windows**](https://github.com/botanko/PS5KBM/releases/latest) · [Video guide](#video-guide) · [Quick start](#quick-start) · [Network requirements](#network-requirements)

![PS5KBM mapper with the 3D DualSense preview](docs/screenshot-map.jpg)

## Video guide

[![Watch the PS5KBM video guide: GTA 6 on PS5 with keyboard and mouse](https://i.ytimg.com/vi/oC2CWrxpBDQ/maxresdefault.jpg)](https://youtu.be/oC2CWrxpBDQ)

**Watch: [GTA 6 on PS5 with Keyboard & Mouse (No Adapter, FREE)](https://youtu.be/oC2CWrxpBDQ)** — a complete walkthrough from download to gameplay.

The video covers:

- Downloading and extracting PS5KBM on Windows.
- Enabling Remote Play on the PS5 and pairing it with chiaki-ng using the 8-digit PIN.
- Choosing **Full stream** or **Controls-only**.
- Setting up keyboard and mouse mappings, including aim tuning.
- Playing GTA 6 on PS5 with no adapter, capture card, or console modification.

The same setup works for any PS5 game — only the in-game mappings need adjusting.

## What it does

- Play with **WASD + mouse** instead of a controller.
- Map every button in a **3D DualSense interface** with per-game profiles.
- **Tuned analog aim** for smooth, responsive camera movement.
- **Vehicle mode** gives the mouse buttons a second meaning while driving.
- Choose **Full stream** (video and audio to your PC) or **Controls-only** (PS5 stays on your TV, lowest latency).

You do not need a physical controller. PS5KBM creates a virtual one and sends standard controller input through Remote Play.

## Is it safe?

PS5KBM does not jailbreak or modify your PS5. It does not touch firmware, game files, or saves. It only sends standard controller input through Remote Play.

- PS5KBM itself never asks for or stores your PSN password. The bundled chiaki-ng handles PSN sign-in and console pairing with the 8-digit PIN shown on your PS5.
- No drivers or kernel components. Everything runs in user mode on your PC.
- No game-memory reading, aimbot, or anti-cheat bypass. This is an input mapper, not a cheat.

## Requirements

| | |
|---|---|
| **PC** | Windows 10 or 11, 64-bit. .NET Framework 4.8 and the WebView2 runtime are normally included; the app offers a WebView2 download link if it is missing. |
| **PS5** | A PS5 with **Settings → System → Remote Play → Enable Remote Play** turned on, signed in with the PSN account you use on the console. |
| **Network** | PC and PS5 on the **same home network** for first-time pairing. NAT Type 1 or 2 recommended; Type 3 may block Remote Play. At least 5 Mbps up and down; 15 Mbps recommended. |
| **Full stream** | A GPU that supports Vulkan 1.2 or newer. Most PCs from the last several years work; chiaki-ng can fall back to OpenGL on older GPUs. |
| **Controls-only** | No video output or GPU decoding required. |

For rest-mode play, also enable **Settings → System → Power Saving → Features Available in Rest Mode → Stay Connected to the Internet** and **Enable Turning On PS5 from Network**.

## Network requirements

**Same network is required for first-time pairing and strongly recommended for play.** “Same network” means the PC and PS5 connect to the same home router. The PS5 can be wired while the PC is on Wi-Fi, or both can be wired; they do not have to use the same Wi-Fi band.

- **Best setup:** PS5 connected by Ethernet, PC on Ethernet or 5 GHz Wi-Fi.
- **Check NAT type on the PS5:** **Settings → Network → Connection Status → Test Internet Connection**. Type 1 or 2 is recommended. Type 3 is strict and may block Remote Play.
- **Mobile hotspot usually will not work.** Phone hotspots and many carrier networks use NAT Type 3 or carrier-grade NAT. Use your home router instead.
- **Guest Wi-Fi, hotel Wi-Fi, and some apartment networks may not work.** They often isolate devices or block the UDP traffic Remote Play needs.
- **Disable VPNs during setup.** A VPN on the PC or router can hide the console from local discovery.

<details>
<summary><b>If the PC and PS5 are not on the same network</b></summary>

- Local Remote Play will not find the console across different networks. Connect both devices to the same home router first.
- After local pairing, chiaki-ng can try a remote connection through PSN. This can work away from home, but it depends on your router and ISP and may fail on NAT Type 3 or carrier-grade NAT.
- If your PS5 shows **NAT Type 3** on your home network: enable **UPnP** on the router, remove double NAT (modem plus router), disable guest/AP isolation, then restart the router and PS5. If it stays Type 3, contact your ISP.
- A mobile hotspot cannot be fixed from the PC. Use home Wi-Fi or a router with a supported NAT type.
- Advanced remote play may need port forwarding. It is not required for local play and is not a guaranteed fix for carrier-grade NAT. See [chiaki-ng's remote connection guide](https://chiaki-ng.com/remote-play-over-internet/).

</details>

## Quick start

1. On the PS5, enable **Settings → System → Remote Play → Enable Remote Play**.
2. Connect the PS5 and PC to the same home router. Ethernet for the PS5 is best.
3. Download `PS5KBM-v1-win64.zip` from [Releases](https://github.com/botanko/PS5KBM/releases/latest), extract the whole folder, and run `PS5KBM.exe`.
4. In **Setup**, choose **Full stream** or **Controls-only**, then press **Apply & launch**.
5. In chiaki-ng, register your console: sign in to PSN when prompted (or paste your PSN Account ID), then enter the 8-digit PIN shown on the PS5.
6. In-game, press **MMB** to enable mappings.

**Full stream** sends video and audio to the PC. **Controls-only** sends only input, so the PS5 stays on your TV and uses the least resources.

## Controls

| Input | Action |
|---|---|
| Mouse | Camera / aim |
| LMB / RMB | R2 / L2 on foot; remapped in Vehicle mode |
| MMB | Enable or disable mappings |
| CapsLock | Toggle on-foot / driving keyboard layout |
| B | Toggle Vehicle mode (mouse buttons) |
| LAlt | Precise aim (hold) |
| Z | Walk modifier (hold) |
| V | Freeze camera |
| WASD | Move / drive |
| Space, C, R, E/F | Cross, Circle, Square, Triangle |
| 1–4 | D-pad |
| Q / Tab | R1 / L1 |
| LShift / G | L3 / R3 |
| M | Touchpad / map |
| Esc / P | Options |
| F8 / Home | Create / PS |

Every binding can be changed in the app.

## Vehicle mode

Press **B** when you get into a vehicle.

- **LMB** drives **R1**.
- **RMB** does nothing.
- **Triangle** exits Vehicle mode automatically.
- Press **B** again to leave manually.

On foot, LMB/RMB return to their normal R2/L2 actions. Change the key, both outputs, automatic exit, and the optional beep in **Map → Camera tuning & hotkeys → Vehicle mode**.

Vehicle mode only changes the mouse buttons. **CapsLock** separately changes the WASD layout for driving.

![Vehicle mode settings](docs/screenshot-vehicle.jpg)

## Camera tuning

The default aim is tuned for smooth, responsive camera movement:

- **Aim speed:** 5.00x
- **Full-stick speed:** 4000 counts/s
- **Response curve:** 0.80
- **Smoothing:** 4 ms
- **Deadzone:** 0
- **Stick floor:** 0.20

Higher aim speed turns faster; lower gives more control. If aim feels too fast or too slow, adjust **Aim speed** first; the other values are already tuned. Change these in **Map → Camera tuning & hotkeys**; **Reset** restores the defaults.

![Camera tuning with the tuned defaults](docs/screenshot-tuning.jpg)

## Troubleshooting

| Problem | What to do |
|---|---|
| Can't find the PS5 or the connection fails | Put the PC and PS5 on the same router. Check the PS5 NAT type; Type 3 may block Remote Play. Disable VPNs. Allow PS5KBM through Windows Firewall. |
| Mobile hotspot does not work | Phone hotspots usually use NAT Type 3 or carrier-grade NAT. Use home Wi-Fi. |
| chiaki-ng does not start | Install the [Microsoft Visual C++ 2015–2022 Redistributable (x64)](https://aka.ms/vs/17/release/vc_redist.x64.exe), then relaunch. |
| The app window does not open | Install the WebView2 Evergreen Runtime when prompted, then relaunch. |
| The stream window is blank | **Controls-only** turns video and audio off by design. Choose **Full stream** in Setup and press **Apply & launch** again. |
| Mouse aim does nothing | Focus the stream window and press **MMB**. Mappings start disabled on purpose. Check the mouseaim plugin status in Setup. |
| Vehicle mode does nothing | Focus the stream window, press **MMB** to enable mappings, then press **B**. Triangle turns Vehicle mode off automatically. |
| Windows SmartScreen warns | The build is unsigned. Verify the SHA-256 from the release page, then choose **More info → Run anyway**. |
| Antivirus flags `mouseaim_hook.dll` or `myinput_inject.exe` | They are input hooks by design. The source is public; build it yourself if you prefer. |

## Build from source

Requires Windows 10/11 and .NET Framework 4.x. Rebuilding the native plugin also needs Visual Studio 2022 with the **Desktop development with C++** workload.

```powershell
.\plugin\build_plugin.ps1   # only when plugin/mouseaim.cpp changes
.\build.ps1                 # full portable bundle
.\build.ps1 -SkipTools      # rebuild the exe only, keep existing tools
```

See [docs/BUILDING.md](docs/BUILDING.md) for bundle and release packaging details.

## Credits and license

PS5KBM is MIT licensed. It bundles [chiaki-ng](https://github.com/chiaki-ng/chiaki-ng) (AGPLv3, unmodified), [MyInput](https://github.com/thisismypassport/myinput) (MIT), Microsoft WebView2, and [Three.js](https://github.com/mrdoob/three.js) (MIT). chiaki-ng is a separate program and remains under its own license.

License texts are in [`packaging/licenses/`](packaging/licenses). chiaki-ng's corresponding source is available at its upstream release tag: <https://github.com/chiaki-ng/chiaki-ng/releases/tag/v1.10.1>.

## Support

PS5KBM is free and fully functional without donations. If it made your setup better, here is how you can support development.

<a href="https://github.com/sponsors/botanko">
  <img src="docs/sponsor-card.svg" alt="Sponsor Botanko on GitHub Sponsors" width="600" height="225">
</a>

**International**
- [GitHub Sponsors](https://github.com/sponsors/botanko) — monthly or one-time
- [PayPal](https://www.paypal.com/ncp/payment/3JNPAANP95NRY) — one-time
- [YouTube membership](https://www.youtube.com/channel/UCmCpDIy3nWfyjO0NURyoanA/join) — monthly

**India**
- UPI ID: `yb.botanko0001@sbi`
- Scan the QR code below with GPay, PhonePe, Paytm, or any UPI app.

<table>
  <tr>
    <td align="center"><img src="web/assets/upi-qr.jpg" alt="UPI QR code for yb.botanko0001@sbi" width="190"><br><sub><b>UPI</b> · India</sub></td>
    <td align="center"><img src="web/assets/paypal-qr.png" alt="PayPal support QR code" width="190"><br><sub><b>PayPal</b> · international</sub></td>
  </tr>
</table>

GitHub Sponsors and PayPal accept supporters worldwide. UPI is the easiest option from India.

## Contributing

Open an issue with your Windows version, PS5 firmware, NAT type, and the exact error. Pull requests are welcome.

## Disclaimer

PS5KBM is an independent community project. It is not affiliated with, endorsed by, or sponsored by Sony Interactive Entertainment or Take-Two Interactive. PlayStation, PS5, and DualSense are trademarks of Sony Interactive Entertainment. GTA and Grand Theft Auto are trademarks of Take-Two Interactive. Use it only with accounts and consoles you own or are authorized to use.
