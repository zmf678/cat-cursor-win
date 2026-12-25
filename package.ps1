param(
    [string]$Version = '2.5.0',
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

# 3. UTF-8 with BOM readme for Windows Notepad compatibility
$ReadmeText = @"
Cat Cursor Win v$Version (Windows 便携版)
=========================================

【使用方法】
直接双击运行 CatCursorWin.exe 即可，无需安装、零额外依赖。
小猫会自动常驻在 Windows 桌面上，完全鼠标穿透，不影响点击任何软件。

【奶蛙 · 捧腹大笑】
从托盘面板顶部选择奶蛙。左键马步出掌，右键定格比耶，中键吐舌扮兔。
静止约 3.8 秒自动大笑，移动鼠标可打断。每次待机只触发一次，自动触发间隔至少 45 秒。
点击「大笑」立即重播，「笑声」开关控制是否出声。
待机动作及笑声参考《奶龙捧腹大笑原版》 https://www.bilibili.com/video/BV1auFZzaE4W/
第三方角色、图像和音视频素材不在源码 MIT 许可范围内。

【Doro · 粉色玫瑰】
在面板顶部选择 Doro。试试左键扑星星、右键送心、中键弹跳和滚轮翻滚。停下来会抱橘子，再趴下睡觉。

【互动玩法】
- 120fps 零拷贝顺滑渲染：采用 Win32 持久化 DIB 分层窗口与 1ms 高精度帧时钟，彻底消除低帧率与卡顿抖动。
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
- 左键单击右下角系统托盘（或溢出栏 ^）里的猫猫图标：弹出快捷设置卡片，一键切换黑猫/橘猫/Doro/奶蛙皮肤、喵声/静音、跟随模式、小猫尺寸、骨骼显示、开机自启，以及动作试玩按钮；点击面板外、按 Esc 或点击右上角的 × 即可收起面板。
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
