# Cat Cursor Win

A lightweight (~4.3 MB), zero-dependency, 120 FPS procedural 2.5D skeletal cat cursor companion for Windows.

一款超轻量（约 4.3 MB）、零外部依赖、120fps 丝滑渲染的 Windows 桌面 2.5D 骨骼互动猫猫光标伴侣。

![Cat Cursor Win Pose Preview](docs/preview.png)

## Features / 核心特性

- **Zero-Dependency Native Windows Executable**: Pure C# compiled against the built-in Windows `.NET Framework 4.x` (`csc.exe`), using persistent Win32 `CreateDIBSection` + `UpdateLayeredWindow` for click-through per-pixel transparency (~1.2 ms/frame).
- **2.5D Skeletal Rig & 360° Locomotion**: Smooth 8-direction / 360° walking and galloping with spine flexion, 3D cone-projected ears, and a 6-node spring-physics tail.
- **Rich Interactive Animations**:
  - **Move / Walk / Run**: Follows your mouse with calm hysteresis deadzone (no jitter when hovering over the cat).
  - **Left / Right / Middle Click**: Pounce toward the pointer, wave with a floating heart, or leap with both paws up.
  - **Drag**: Crouched pounce pose with vertical tail.
  - **Scroll**: Smooth curl-in → angular-momentum rolling furball with speed arcs → elastic uncurl.
  - **Volume Keys**: Pressing system volume up/down triggers a `MEOW!` comic bubble and synthesized meow sound.
  - **Load**: Detects Windows busy/wait cursors and turns the cat's eyes into spinning golden loading arcs.
  - **Shake Gently / Shake Hard**: Wobbly shimmy on gentle shake; upside-down dazed flop on hard shake.
  - **Rest / Sleep**: Smooth progression `Idle → Sit → Lie down → Sleep (z)` and wake-up stretch.
- **System Tray Quick-Settings Panel**: Left-click the tray cat icon to switch **Black / Orange / Doro / 奶蛙**, **Follow / Sticky mode**, **Size (0.75x / 1.0x / 1.35x)**, **Mute**, **Show Bones**, **Auto-Start**, and test any animation.

![Quick Settings Popup](docs/settings_preview.png)

## 奶蛙 · 捧腹大笑

进入托盘面板选择「奶蛙」。静止约 3.8 秒会开始捧腹大笑，移动鼠标可打断自动表演。一次待机只触发一次，两次自动触发至少相隔 45 秒。要立即重播，点击「动作试玩」中的「大笑」。面板上的「笑声」沿用原来的声音开关，关闭后保留动作。

左键马步出掌，右键定格比耶，中键跳起吐舌。角色使用提供的六张参考图制作，笑声及待机帧来自[奶龙捧腹大笑原版](https://www.bilibili.com/video/BV1auFZzaE4W/)，裁切区域作了补绘。程序运行时离线读取内置资源。第三方角色、图像及音视频素材不在源码 MIT 许可范围内。

## Doro · 粉色玫瑰

在快捷设置顶部选择 Doro。左键扑星星，右键歪头送心，中键星星眼弹跳。滚轮翻滚，停下来抱橘子，再趴下睡觉。皮肤选择会和尺寸、音效一起保存。

单击托盘图标打开快捷设置。点面板外、按 Esc 或点右上角的 × 可收起面板，角色仍会运行。底部的「退出」会关闭整个程序。

## 点击与托盘排查

- 左键朝光标扑拍，右键歪头招手，中键双爪起跳。连点五下会冒出 MEOW! 气泡。
- 托盘图标可能在任务栏的「显示隐藏的图标」中。再次运行程序可打开设置并重新注册图标。
- 若提示低完整性，请退出旧实例，将可信的便携包重新解压到普通用户文件夹后运行。低完整性的 EXE 可能仍会跟随光标，却无法响应普通窗口上的点击或注册托盘图标。无需管理员权限。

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
