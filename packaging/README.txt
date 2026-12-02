PS5KBM v1 portable bundle
=========================

Play PS5 games with a keyboard and mouse on Windows.

Run PS5KBM.exe from this folder. Keep the whole folder together: the app
needs the bundled tools that sit next to the executable.

Included
--------
  PS5KBM.exe          The mapper, setup, and stream host.
  Play.bat            Optional launcher for PS5KBM.exe.
  chiaki-ng-Win\      chiaki-ng 1.10.1 (portable).
  MyInput_Windows\    MyInput for Windows, including the bundled mouseaim
                      plugin.
  runtime\WebView2\   Optional offline WebView2 runtime
                      (only in bundles built with -BundleRuntime).
  licenses\           Full license texts for the bundled open-source projects.
  LICENSE.txt         PS5KBM's MIT license.
  SOURCE-OFFER.txt    Where to get the source for the bundled components.
  THIRD-PARTY-NOTICES.txt

No installation, no drivers, and no manual path setup are required.

First run
---------
1. On the PS5, enable Settings > System > Remote Play > Enable Remote Play.
2. Connect the PC and PS5 to the same home router. Ethernet for the PS5 is best.
3. Run PS5KBM.exe (or Play.bat).
4. Open the Setup tab, choose Full stream or Controls-only, then press
   "Apply & launch".
5. In chiaki-ng, register your console: sign in to PSN when prompted (or
   paste your PSN Account ID), then enter the 8-digit PIN shown on the PS5.
6. In-game, press the enable key (MMB by default) to turn mappings on.
   CapsLock toggles the driving layout, B toggles Vehicle mode, and LAlt is
   precise aim. Change every binding in the Map tab.

Network
-------
Same-network play is required for first-time pairing and strongly
recommended for play. The PS5 can be wired while the PC is on Wi-Fi. Check
the PS5 NAT type under Settings > Network > Connection Status > Test
Internet Connection. NAT Type 1 or 2 is recommended. Type 3 may block
Remote Play. Sony recommends at least 5 Mbps up and down, and 15 Mbps for
the best experience.

Mobile hotspots usually will not work: phone hotspots and many carrier
networks use NAT Type 3 or carrier-grade NAT. Guest Wi-Fi, hotel Wi-Fi, and
some apartment networks may also block the UDP traffic Remote Play needs.
Disable VPNs during setup.

After local pairing, chiaki-ng can try a remote connection through PSN.
This can work away from home, but it depends on your router and ISP and may
fail on NAT Type 3 or carrier-grade NAT. Local play does not need port
forwarding. See https://chiaki-ng.com/remote-play-over-internet/ for details.

Controls
--------
  Mouse move        Camera / aim
  LMB / RMB         R2 / L2 on foot; remapped in Vehicle mode
  MMB               Enable or disable mappings
  CapsLock          Toggle on-foot / driving keyboard layout
  B                 Toggle Vehicle mode (mouse buttons)
  LAlt              Precise aim (hold)
  Z                 Walk modifier (hold)
  V                 Freeze camera
  WASD              Move / drive
  Space, C, R, E/F  Cross, Circle, Square, Triangle
  1-4               D-pad
  Q / Tab           R1 / L1
  LShift / G        L3 / R3
  M                 Touchpad / map
  Esc / P           Options
  F8 / Home         Create / PS

Vehicle mode
------------
Press B in the stream window when you get into a vehicle. Left click drives
R1 and right click does nothing by default; press B again, or press Triangle
to leave vehicle mode. Change the toggle key, both mouse outputs, automatic
exit, and the optional beep in Map > Camera tuning & hotkeys > Vehicle mode.
On foot the mouse buttons keep their normal R2 / L2 actions. Vehicle mode is
separate from CapsLock: CapsLock changes the WASD driving layout, while B
changes the mouse buttons.

The camera defaults are tuned for smooth, responsive aim: 5.00x aim speed,
4000 counts/s full-stick speed, 0.80 response curve, 4 ms smoothing, no input
deadzone, and a 0.20 stick floor. Change them in the Map tab's Camera tuning
card.

If Windows SmartScreen warns about an unsigned app
---------------------------------------------------
PS5KBM is a free community build without a commercial code-signing
certificate. Choose "More info" > "Run anyway" only if you downloaded the
bundle from the official release page.

Troubleshooting
---------------
"Bundled tools were not found"
    The folder was moved or partially deleted. Re-extract the complete
    portable folder so PS5KBM.exe, chiaki-ng-Win\, and MyInput_Windows\
    stay together.

chiaki-ng does not start
    Install the Microsoft Visual C++ 2015-2022 Redistributable (x64) from
    https://aka.ms/vs/17/release/vc_redist.x64.exe, then relaunch.

The stream window is blank
    Controls-only mode turns off video and audio by design. In Setup, select
    Full stream and press Apply & launch again.

Mouse aim does nothing
    Mappings start disabled. Focus the chiaki window and press the enable key.
    Make sure the mouseaim plugin check in Setup is green.

Vehicle mode does nothing
    Focus the stream window, press the enable key (MMB by default), then
    press B. Triangle turns Vehicle mode off automatically.

Licenses and source
-------------------
chiaki-ng is licensed under the GNU AGPLv3. MyInput is licensed under MIT.
PS5KBM itself is MIT-licensed; see LICENSE.txt. See THIRD-PARTY-NOTICES.txt,
SOURCE-OFFER.txt, and the licenses folder for details and source links.
PS5KBM is not affiliated with Sony Interactive Entertainment or Take-Two
Interactive.
