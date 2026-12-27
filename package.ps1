param(
    [string]$Version = '2.9.2',
    [string]$SignedExePath = '',
    [switch]$SkipBuild
)

$ErrorActionPreference = 'Stop'

$Root = Split-Path -Parent $MyInvocation.MyCommand.Path
$ReleaseDir = Join-Path $Root 'release'
$StageDir = Join-Path $ReleaseDir "CatCursorWin-v$Version-win"
$ZipPath = Join-Path $ReleaseDir "CatCursorWin-v$Version-win.zip"
$ShaPath = Join-Path $ReleaseDir 'SHA256.txt'

# 1. Build fresh executable unless skipped by CI (e.g. after SignPath signing)
if (-not $SkipBuild) {
    & powershell -NoProfile -ExecutionPolicy Bypass -File (Join-Path $Root 'build.ps1')
    if ($LASTEXITCODE -ne 0) { throw "Build failed" }
}

$SourceExe = if (-not [string]::IsNullOrWhiteSpace($SignedExePath)) {
    $SignedExePath
} else {
    Join-Path $Root 'CatCursorWin.exe'
}

if (-not (Test-Path $SourceExe)) {
    throw "Executable not found at $SourceExe"
}

# 2. Prepare clean staging directory
if (Test-Path $StageDir) { Remove-Item -Recurse -Force $StageDir }
if (Test-Path $ZipPath) { Remove-Item -Force $ZipPath }
New-Item -ItemType Directory -Force -Path $StageDir | Out-Null

Copy-Item $SourceExe (Join-Path $StageDir 'CatCursorWin.exe')
Copy-Item -LiteralPath (Join-Path $Root 'LICENSE') -Destination (Join-Path $StageDir 'LICENSE.txt')
Copy-Item -LiteralPath (Join-Path $Root 'PawCursor.LICENSE.txt') -Destination $StageDir

# 3. UTF-8 with BOM readme for Windows Notepad compatibility
$ReadmeText = @"
Cat Cursor Win v$Version (Windows 便携版)
=========================================

【使用方法】
直接双击运行 CatCursorWin.exe 即可，无需安装、零额外依赖。
伙伴会自动常驻在 Windows 桌面上，完全鼠标穿透，不影响点击任何软件。

若旧版仍在运行，请在旧版托盘菜单中先选「退出」，再双击新版 EXE。

【松宝 · 新月同行】
首次使用时默认选择松宝。升级会优先沿用主版设置。若只有松宝测试版的配置，也会读取原有选择。
单击托盘图标，在「3D 伙伴」右下角选择松宝。
按中键让松宝送出超棒贴纸，按住左键拖动推松果。滚轮向上往左侧翻，向下往右侧翻。
连滚时只记住最近的方向，落地后再换向。停止滚动后不会补做积压的翻滚。
在「动作和语音」中，拉钩钩、超棒贴纸、好嘛、不痛不痛、等等我各有三段短应答，重复点按即可轮换。
关闭「角色语音」后仍能看到贴纸和动作。松宝原画、贴纸及应答短音的权利归各自权利人所有。

【糯糯】
本版沿用原图的表情、刘海和服饰，减淡了背面发束与袖口的描边。
在「3D 伙伴」中选择糯糯。点「10 段原声」按语气点播，点「糯糯」或「说话」轮换播放。
打开「动作和语音」试玩「左右摇摆」「委屈回头」。中键、摸头和挠耳试玩会触发不同语气。
按住左键拖动时她会抱着遥控器。点「转一圈」查看不同角度。按 Esc 或点击面板外回到桌面。
造型参考《弗糯糯-赤鬼》GIF 与 https://www.bilibili.com/video/BV1XKV66qEJS/
新增的九段语音及造型参考来自芋元u_u《糯糯纯享版》 https://www.bilibili.com/video/BV1urab6SEfq/
角色、图像及录音归各自权利人所有。

【Doro 角色语音】
经典 Doro 在「动作试玩」下方点播。Doro 3D 点击「动作和语音」后点播。
「说话」、快速连点五次或按音量键触发短叫，中键或翻倒触发长喊。
经典版点 Orange! 会抱橘子，3D 版拖动推橘子会说 Orange!。关闭「角色语音」仍有口型和气泡。
原声选自凑企鹅大作战《Doro纯享版》 https://www.bilibili.com/video/BV1w3QEBJE1J/
角色与音视频素材不属于源码 MIT 许可范围。
3D 版粉色发髻固定在头上，点「转一圈」查看各个方向。

【直立伙伴动作更新】
Doro 3D 和菲比啾比的头部随肩膀转动，挠耳、洗脸、扑蝶、睡觉和起身的动作已调整。
在「动作试玩」中点「挠耳」即可体验，也可以打开「显示骨骼」查看头颈和手肘的连接。

【菲比啾比】
单击托盘图标，在「3D 伙伴」中选择菲比啾比，点「动作和语音」可逐句点播。
点「说话」、快速连点五下左键或按音量键会说「哇菲比啾比」，中键拍击会说「菲啾比」。
按住左键拖动推雪球会说「菲八」。轻抚头发会出现爱心。关闭「角色语音」仍可看字幕和口型。
点「转一圈」可看不同方向，按 Esc 或点击面板外回到桌面。
角色参考提供的三视图和坐姿图制作，语音从提供的视频剪取。角色和语音不属于源码 MIT 许可的授权范围。

【Doro 3D】
单击托盘图标，在「3D 伙伴」中选择 Doro 3D。点击「转一圈」看不同方向。
新版 Doro 是双脚直立造型。与 3D 黑猫共用追逐、飞扑、转身和休息的节奏。
左右键分别用左手和右手拍击，中键双手拍击，按住左键拖动推橘子，滚轮翻滚。
也可在面板中点「推橘子」试玩。其他七种 3D 猫咪仍使用毛线球。
在头发上轻轻移动可以摸头。另有洗脸、踩奶、挠耳、扑蝶等互动。
在「更多动作」中可单独试玩站立、慢走、奔跑、端坐、趴下、伸懒腰和摸头。
喜欢扑星、送心、星星跳和抱橘子时，请选择「经典伙伴」中的 Doro。
面板打开时桌宠在左侧舞台中预览，按 Esc 或点击面板外回到桌面。

【3D 猫咪】
可选黑猫、橘猫、爱心白、三花、银虎斑、狸花、暹罗，随机猫咪只从这七款中选择。
陪伴追随模式下慢速抚摸会呼噜，快速拉远有机会触发飞扑。左、右、中键分别拍左爪、右爪、双爪。
按住拖动抱毛线球。试试洗脸、踩奶、挠耳、扑蝶。舞台外不会替换系统指针。
紧贴光标模式优先跟随。下次启动保留角色、模式、尺寸和音效选择。
3D 猫咪和短音效改编自 miniongk/PawCursor，完整声明见 PawCursor.LICENSE.txt。
https://github.com/miniongk/PawCursor

【奶蛙 · 捧腹大笑】
从托盘面板顶部选择奶蛙。左键马步出掌，右键定格比耶，中键吐舌扮兔。
静止约 3.8 秒自动大笑，移动鼠标可打断。每次待机只触发一次，自动触发间隔至少 45 秒。
点击「大笑」立即重播，「笑声」开关控制是否出声。
待机动作及笑声参考《奶龙捧腹大笑原版》 https://www.bilibili.com/video/BV1auFZzaE4W/
第三方角色、图像和音视频素材不在源码 MIT 许可范围内。

【Doro · 粉色玫瑰】
在面板顶部选择 Doro。试试左键扑星星、右键送心、中键弹跳和滚轮翻滚。停下来会抱橘子，再趴下睡觉。

【经典猫咪互动】
- 采用 Win32 分层窗口。活动时目标 120 fps，睡眠时降至 30 fps。
- 移动 / 奔跑：2.5D 骨骼 360° 追随鼠标移动，远距离自动小跑，尾巴带弹簧物理；鼠标停在猫身上时猫会安静看着光标，不会乱抖。
- 左键 / 右键 / 中键点击：左键朝光标扑拍小星星，右键歪头招手送爱心，中键双爪星星跳。快速连点五下会冒出 MEOW! 气泡。
- 按住左键拖拽：压低前身翘起尾巴做扑抓动作。
- 滚轮滚动：平滑蜷缩入球 → 真实角动量惯性翻滚（高速滚带旋转速度弧线）→ 停滚平滑舒展回弹。
- 音量键（Volume）：按键盘/耳机音量加减键触发 MEOW! 气泡与喵声。
- 轻晃 / 猛晃鼠标：轻晃竖起摇摆；猛晃翻倒四脚朝天。
- 系统加载等待（Load）：Windows 转圈光标时坐正，双眼旋转金色加载弧线。
- 静止休息（Rest）：停住依次坐下 → 趴下 → 蜷缩睡觉飘 z，再动鼠标伸懒腰醒来。

【右下角托盘图标与快捷设置面板】
- 再次运行 CatCursorWin.exe 可打开设置并重新注册托盘图标。
- 若提示低完整性，请将可信的 ZIP 重新解压到普通用户文件夹再运行。无需管理员权限。
- 左键单击右下角系统托盘（或溢出栏 ^）里的猫猫图标：弹出快捷设置卡片，一键切换经典伙伴和 3D 伙伴、喵声/静音、跟随模式、小猫尺寸、骨骼显示、开机自启，以及动作试玩按钮；点击面板外、按 Esc 或点击右上角的 × 即可收起面板。
- 右键托盘猫猫图标：也可呼出传统右键快捷菜单或退出程序。

【桌面快捷方式】
双击同目录下的“创建桌面快捷方式.bat”即可在桌面生成带猫猫图标的快捷方式。
"@
[System.IO.File]::WriteAllText((Join-Path $StageDir '使用说明.txt'), $ReadmeText, (New-Object System.Text.UTF8Encoding($true)))

# 4. Handy desktop shortcut creator (.bat, ASCII-safe PowerShell invocation)
$ShortcutBat = @"
@echo off
powershell -NoProfile -ExecutionPolicy Bypass -Command "`$ws = New-Object -ComObject WScript.Shell; `$lnk = `$ws.CreateShortcut([Environment]::GetFolderPath('Desktop') + '\Cat Cursor Win.lnk'); `$lnk.TargetPath = '%~dp0CatCursorWin.exe'; `$lnk.WorkingDirectory = '%~dp0'; `$lnk.IconLocation = '%~dp0CatCursorWin.exe,0'; `$lnk.Save()"
echo Desktop shortcut created: Cat Cursor Win.lnk
pause
"@
[System.IO.File]::WriteAllText((Join-Path $StageDir '创建桌面快捷方式.bat'), $ShortcutBat, [System.Text.Encoding]::ASCII)

# 5. Create zip archive
Compress-Archive -Path (Join-Path $StageDir '*') -DestinationPath $ZipPath -CompressionLevel Optimal

# 6. Write SHA-256 receipt
$exeHash = (Get-FileHash -Path (Join-Path $StageDir 'CatCursorWin.exe') -Algorithm SHA256).Hash
$zipHash = (Get-FileHash -Path $ZipPath -Algorithm SHA256).Hash
$shaContent = @(
    "$zipHash  CatCursorWin-v$Version-win.zip"
    "$exeHash  CatCursorWin.exe"
) -join "`r`n"
[System.IO.File]::WriteAllText($ShaPath, $shaContent + "`r`n", [System.Text.Encoding]::ASCII)

Write-Host "Packaged successfully:"
Write-Host ("  Folder : {0}" -f $StageDir)
Write-Host ("  Zip    : {0} ({1:N1} KB)" -f $ZipPath, ((Get-Item $ZipPath).Length / 1KB))
Write-Host ("  SHA256 : {0}" -f $ShaPath)
