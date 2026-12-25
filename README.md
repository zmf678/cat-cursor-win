# Cat Cursor Win

A lightweight (~94 KB), zero-dependency, 120 FPS procedural 2.5D skeletal cat cursor companion for Windows.

一款超轻量（约 94 KB）、零外部依赖、120fps 丝滑渲染的 Windows 桌面 2.5D 骨骼互动猫猫光标伴侣。

![Cat Cursor Win Pose Preview](docs/preview.png)

## Features / 核心特性

- **Zero-Dependency Native Windows Executable**: Pure C# compiled against the built-in Windows `.NET Framework 4.x` (`csc.exe`), using persistent Win32 `CreateDIBSection` + `UpdateLayeredWindow` for click-through per-pixel transparency (~1.2 ms/frame).
- **2.5D Skeletal Rig & 360° Locomotion**: Smooth 8-direction / 360° walking and galloping with spine flexion, 3D cone-projected ears, and a 6-node spring-physics tail.
- **Rich Interactive Animations**:
  - **Move / Walk / Run**: Follows your mouse with calm hysteresis deadzone (no jitter when hovering over the cat).
  - **Left / Right / Middle Click**: Multi-stage anticipation crouch → spring hop & paw-swat arc with click ripple → elastic settle.
  - **Drag**: Crouched pounce pose with vertical tail.
  - **Scroll**: Smooth curl-in → angular-momentum rolling furball with speed arcs → elastic uncurl.
  - **Volume Keys**: Pressing system volume up/down triggers a `MEOW!` comic bubble and synthesized meow sound.
  - **Load**: Detects Windows busy/wait cursors and turns the cat's eyes into spinning golden loading arcs.
  - **Shake Gently / Shake Hard**: Wobbly shimmy on gentle shake; upside-down dazed flop on hard shake.
  - **Rest / Sleep**: Smooth progression `Idle → Sit → Lie down → Sleep (z)` and wake-up stretch.
- **System Tray Quick-Settings Panel**: Left-click the tray cat icon to switch **Black / Orange coat**, **Follow / Sticky mode**, **Size (0.75x / 1.0x / 1.35x)**, **Mute**, **Show Bones**, **Auto-Start**, and test any animation.

![Quick Settings Popup](docs/settings_preview.png)

## Build Locally / 本地编译

Requires Windows 10/11 (uses built-in `.NET Framework 4.x` `csc.exe`, no Visual Studio or NuGet needed):

```powershell
# Compile CatCursorWin.exe with embedded multi-size cat icon
powershell -ExecutionPolicy Bypass -File .\build.ps1

# Build and package portable zip + SHA256.txt
powershell -ExecutionPolicy Bypass -File .\package.ps1
```

## Privacy & Code Signing / 隐私与代码签名

- **100% Offline & Local**: Zero network requests, zero telemetry, zero input logging. See [CODE_SIGNING_POLICY.md](CODE_SIGNING_POLICY.md) and [SECURITY.md](SECURITY.md).
- **Open Source Code Signing**: Release workflows (`.github/workflows/release.yml`) are built on GitHub-hosted `windows-latest` runners and pre-configured for [SignPath Foundation](https://signpath.org/) open-source code signing.
  - *Once approved by SignPath Foundation, official releases will be signed with: "Free code signing provided by SignPath.io, certificate by SignPath Foundation".*

## License

[MIT](LICENSE)
