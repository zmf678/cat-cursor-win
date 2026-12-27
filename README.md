# Cat Cursor Win

A portable Windows cursor companion with four classic characters, seven 3D cat coats, Doro 3D and Phoebe.

Windows 单文件桌宠。单击托盘图标打开设置，切换 4 款经典伙伴和 9 款 3D 伙伴。运行时离线，支持点击穿透。若已运行旧版，请先在旧版托盘菜单选择「退出」，再启动新版。

## v2.7.2 · Doro 的原声与发髻

**经典 Doro** 的三枚语音按钮位于「动作试玩」下方。**Doro 3D** 在「动作和语音」中点播。两版都可以关闭「角色语音」，保留气泡和口型。

| 点播 | 经典 Doro | Doro 3D |
| --- | --- | --- |
| Doro! | 说话、快速连点五次或按音量键 | 说话、快速连点五次或按音量键 |
| Doro～! | 中键星星跳或猛晃 | 中键双手拍击或翻倒 |
| Orange! | 点播时抱橘子，自动坐下不出声 | 按住左键拖动推橘子 |

短叫和橘子各有两种语气，重复触发时交替播放。五段非音乐语音取自凑企鹅大作战的 [《Doro纯享版》](https://www.bilibili.com/video/BV1w3QEBJE1J/)，原视频中约为 1.70–2.25 秒、32.63–33.08 秒、40.94–42.46 秒、44.08–44.93 秒和 28.83–29.80 秒。角色与录音权利归各自权利人，源码 MIT 许可不包含这些素材。

3D 版的粉色发髻固定在头部，花纹在模型表面的位置不随视角变化。可以点「转一圈」查看。

## v2.7.1 · Doro 和菲比的动作

两位直立伙伴共用颈部关节。挠耳时坐稳，肩膀随头轻倾，手腕在耳边轻挠。洗脸时手贴近脸颊，扑蝶和说话时上身随头抬起。趴下时手放在脸侧，菲比的长发沿背部垂落。

在「动作试玩」中点「挠耳」「洗脸」「扑蝶」查看效果。打开「显示骨骼」可查看头、颈、肩和手臂的联动。原有的推橘子、推雪球与三句语音设置保持不变。

## v2.7.0 · 菲比啾比

在「3D 伙伴」右下角选择 **菲比啾比**。点击「动作和语音」可以逐句点播，每句都有对应的动作。关闭「角色语音」后，字幕和口型仍会显示。

![菲比啾比的动作和语音](docs/phoebe-panel.png)

| 操作 | 原声 | 视频截取区间（秒） |
| --- | --- | --- |
| 点「说话」、按音量键或快速左键连点五次 | 哇菲比啾比 | 2.975–4.063 |
| 中键双手拍击 | 菲啾比 | 6.709–7.896 |
| 按住左键拖动推雪球 | 菲八 | 5.928–6.426 |

轻抚头发会出现爱心，摸头动作没有语音。

![菲比啾比程序渲染三视图](docs/phoebe-model.png)

菲比与 Doro 3D 共用直立骨架和动作计时。帽檐、帽冠、金发、衣袖和围巾由 `src/PhoebeMesh.cs` 与 `src/Phoebe3D.cs` 生成，`src/PhoebePaint.cs` 绘制表情和衣饰。三句语音从提供的视频中剪出，经过轻度降噪、淡入淡出和音量平衡，保存在 `assets/Phoebe/`。程序按声音强弱驱动嘴形，无需联网或额外下载。角色和原声不属于源码 MIT 许可的授权范围。

## v2.6.1 · 直立版 Doro 3D

选择「3D 伙伴」中的 **Doro 3D**。点击「转一圈」看侧面和背面。在「动作试玩」中直接试玩左手拍击、右手拍击、双手拍击、滚轮翻滚、拖动推橘子、加载、转圈、翻倒、睡觉、喵声、飞扑、洗脸、踩奶、挠耳和扑蝶。「更多动作」可试站立、慢走、奔跑、端坐、趴下、伸懒腰和摸头。

![Doro 3D 程序渲染三视图](docs/doro-model.png)

3D 角色使用同一套追踪、步态相位、动作计时与拍击触地帧。Doro 3D 用双手推橘子，七种 3D 猫咪仍然玩毛线球。Doro 按提供的三视图改为双脚站立，双手负责拍击、搓脸和推橘子。黑猫和 Doro 的肢体长度、支撑点和手脚轨迹各自适配。日常使用中两次随机行为可能不同。

- `src/DoroMesh.cs` 根据 `assets/DoroViews.png` 的正面、侧面、背面轮廓建立立体截面和发饰，并读取图中材质。
- `src/DoroRig.cs` 将共用动作的相位、力度和接触时间转换为直立姿势。
- `src/Doro3D.cs` 负责动态关节、深度遮挡、发束、面部、玫瑰及双层蝴蝶结。
- 切换到「经典伙伴」中的 Doro 仍可使用原版扑星、送心、星星跳和抱橘子。

![经典 Doro 原版动作参考](docs/doro-poses.png)

## 3D 猫咪

从黑猫、橘猫、爱心白、三花、银虎斑、狸花、暹罗中选择，或点「随机猫咪」。慢速抚摸会呼噜，拉远鼠标有机会触发助跑飞扑。左右键分别拍爪，中键双爪，拖动抱毛线球。可试玩洗脸、踩奶、挠耳和扑蝶。面板的小红点只在舞台内出现，Windows 指针保持原样。

桌宠在面板打开时移到预览舞台，按 Esc 或点击面板之外回到桌面。「陪伴追随」支持自然追逐和抚摸。「紧贴光标」优先保持与指针的固定偏移。活动、预览和睡眠的目标帧率分别是 120、60 和 30 fps，实际帧率取决于硬件及显示缩放。

![Cat Cursor Win Pose Preview](docs/preview.png)

## Classic companions / 经典伙伴

- **Zero-Dependency Native Windows Executable**: Pure C# compiled against the built-in Windows `.NET Framework 4.x` (`csc.exe`), using persistent Win32 `CreateDIBSection` + `UpdateLayeredWindow` for click-through per-pixel transparency.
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

# Offline regression suite and reference sheet
powershell -ExecutionPolicy Bypass -File .\build.ps1 -Test
Start-Process -FilePath .\CatCursorWin.exe -ArgumentList '--render-doro', 'doro.png' -Wait
Start-Process -FilePath .\CatCursorWin.exe -ArgumentList '--render-doro-3d', 'doro-3d.png' -Wait

Start-Process -FilePath .\CatCursorWin.exe -ArgumentList '--render-phoebe-3d', 'phoebe-3d.png' -Wait

# Build and package portable zip + SHA256.txt
powershell -ExecutionPolicy Bypass -File .\package.ps1
```

## 导出 Doro 静态模型

如需在 Blender 中查看或编辑模型，可安装 Python、NumPy 和 SciPy 后运行 `powershell -File .\tools\export-model.ps1`。文件输出到 `release/model/Doro-v2.6.1.glb`。这一步是可选的。桌宠程序本身不依赖 Python 或 Blender。

GLB 含 24 个部件和嵌入式材质图。头部按原截面导出，躯干与手臂由桌宠的体积参数生成表面。模型为静态站姿，不含运行时表情、骨骼动画和描边。程序里的动画分别由 `Kitten.cs` 与 `DoroRig.cs` 计算。用户提供的三视图只用于本地项目及其派生成果，源码许可不覆盖角色和美术资产。

## Privacy & Code Signing / 隐私与代码签名

- **100% Offline & Local**: Zero network requests, zero telemetry, zero input logging. See [CODE_SIGNING_POLICY.md](CODE_SIGNING_POLICY.md) and [SECURITY.md](SECURITY.md).
- **Open Source Code Signing**: Release workflows (`.github/workflows/release.yml`) are built on GitHub-hosted `windows-latest` runners and pre-configured for [SignPath Foundation](https://signpath.org/) open-source code signing.
  - *Once approved by SignPath Foundation, official releases will be signed with: "Free code signing provided by SignPath.io, certificate by SignPath Foundation".*

## License / 来源与许可

Cat Cursor Win 源码使用 [MIT 许可](LICENSE)。第三方角色、图像及音视频的权利归各自权利人所有。

3D 猫咪的模型、着色、追踪、步态、手势及 11 个本地短音效改编自 [miniongk/PawCursor](https://github.com/miniongk/PawCursor/tree/c3ba27620de2fee0ee185be4b52a94fc60deb681)，Copyright (c) 2026 miniongk。对应文件位于 `src/PawCursor/` 和 `assets/PawCursor/`。桌面输入、托盘和设置使用本项目实现。保留 [PawCursor 完整 MIT 许可](PawCursor.LICENSE.txt)，构建时将两份许可嵌入 EXE，便携包同时附带文本副本。
