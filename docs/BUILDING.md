# Building PS5KBM

## Requirements

- Windows 10 or 11, 64-bit.
- .NET Framework 4.x (the build uses the compiler included with Windows).
- Visual Studio 2022 with the **Desktop development with C++** workload, only if you need to rebuild the native `mouseaim` plugin.
- The WebView2 SDK files required by the build are vendored in `vendor/webview2/sdk/`.

## Build the plugin

Only needed when `plugin/mouseaim.cpp` or `plugin/mouseaim.def` changes:

```powershell
.\plugin\build_plugin.ps1
```

This writes `plugin/build/x64/mouseaim_hook.dll` and `plugin/build/Win32/mouseaim_hook.dll`.

## Build the app

```powershell
.\build.ps1
```

`build.ps1` produces:

- `dist\PS5KBM.exe`
- `dist\SHA256SUMS.txt`
- the packaging files copied from `packaging\`
- the portable tool folders, when they are available

To rebuild only the executable and leave the existing `dist\chiaki-ng-Win\` and `dist\MyInput_Windows\` in place:

```powershell
.\build.ps1 -SkipTools
```

## Full portable bundle

`build.ps1` looks for the bundled tools in this order:

1. `vendor\chiaki-ng-Win\` and `vendor\MyInput_Windows\`
2. `..\chiaki-ng-Win\` and `..\MyInput_Windows\`

Put a portable **chiaki-ng 1.10.1** build in `vendor\chiaki-ng-Win\` and a MyInput Windows build in `vendor\MyInput_Windows\`, then run `.\build.ps1`.

For an offline WebView2 bundle, place the fixed-version runtime in `vendor\webview2\runtime\<version>\...` and run:

```powershell
.\build.ps1 -BundleRuntime
```

The output in `dist\` is the folder to package for a release.

## Release packaging

1. Rebuild the plugin if `plugin\mouseaim.cpp` or `plugin\mouseaim.def` changed.
2. Run `.\build.ps1` with `vendor\chiaki-ng-Win\` and `vendor\MyInput_Windows\` present.
3. Confirm `dist\SHA256SUMS.txt` lists the new `PS5KBM.exe`.
4. Create a folder named `PS5KBM` containing the contents of `dist\`.
5. Zip that folder as `PS5KBM-v1-win64.zip`.
6. Attach it to the `v1` GitHub release and record the ZIP SHA-256 in the release description.

Do not upload loose `dist\` files, local logs, `.bak` files, or personal configs.

## Repository layout

```
src/            C# WinForms host, local bridge, chiaki window embedding
web/            HTML/CSS/JS interface and 3D viewer
plugin/         mouseaim MyInput plugin (C++) and build script
packaging/      README, notices, licenses, Play.bat
vendor/         Required WebView2 SDK files (runtime is downloaded, not committed)
tools/          Optional model build helper
docs/           Screenshots and this build guide
```

## WebView2 SDK

The vendored SDK is trimmed to the three files the build embeds:

- `vendor/webview2/sdk/lib/net462/Microsoft.Web.WebView2.Core.dll`
- `vendor/webview2/sdk/lib/net462/Microsoft.Web.WebView2.WinForms.dll`
- `vendor/webview2/sdk/runtimes/win-x64/native/WebView2Loader.dll`

The package metadata, license, and notice are kept for provenance. The full SDK is not required to build PS5KBM.
