param([switch]$Test)
$ErrorActionPreference = 'Stop'

$Root = Split-Path -Parent $MyInvocation.MyCommand.Path
$SrcDir = Join-Path $Root 'src'
$OutExe = Join-Path $Root 'CatCursorWin.exe'
$IcoPath = Join-Path $Root 'CatCursorWin.ico'
$Csc = 'C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe'

if (-not (Test-Path $Csc)) {
    throw "csc.exe not found at $Csc"
}

# Stop existing running instance if overwriting
Get-Process -Name CatCursorWin -ErrorAction SilentlyContinue |
    Where-Object { $_.Path -eq $OutExe } | Stop-Process -Force
Start-Sleep -Milliseconds 250

# Generate crisp multi-size PNG-compressed .ico (16, 32, 48, 256)
Add-Type -AssemblyName System.Drawing
function New-CatIconPng([int]$sz) {
    $bmp = New-Object System.Drawing.Bitmap($sz, $sz, [System.Drawing.Imaging.PixelFormat]::Format32bppArgb)
    $g = [System.Drawing.Graphics]::FromImage($bmp)
    $g.Clear([System.Drawing.Color]::Transparent)
    $g.SmoothingMode = [System.Drawing.Drawing2D.SmoothingMode]::AntiAlias
    $g.CompositingQuality = [System.Drawing.Drawing2D.CompositingQuality]::HighQuality
    $g.PixelOffsetMode = [System.Drawing.Drawing2D.PixelOffsetMode]::HighQuality

    $s = $sz / 32.0
    $g.ScaleTransform($s, $s)

    $wp = New-Object System.Drawing.Pen([System.Drawing.Color]::White, 2.6)
    $wp.LineJoin = [System.Drawing.Drawing2D.LineJoin]::Round
    $bodyBrush = New-Object System.Drawing.SolidBrush([System.Drawing.Color]::FromArgb(255, 16, 16, 19))
    $eyePen = New-Object System.Drawing.Pen([System.Drawing.Color]::FromArgb(255, 246, 214, 118), 1.8)
    $glintBrush = New-Object System.Drawing.SolidBrush([System.Drawing.Color]::FromArgb(230, 255, 252, 232))

    $e1 = [System.Drawing.PointF[]]@(
        (New-Object System.Drawing.PointF(4.2, 15.5)),
        (New-Object System.Drawing.PointF(5.2, 3.2)),
        (New-Object System.Drawing.PointF(14.2, 10.2))
    )
    $e2 = [System.Drawing.PointF[]]@(
        (New-Object System.Drawing.PointF(17.8, 10.2)),
        (New-Object System.Drawing.PointF(26.8, 3.2)),
        (New-Object System.Drawing.PointF(27.8, 15.5))
    )
    $head = New-Object System.Drawing.RectangleF(4.2, 8.6, 23.6, 19.6)

    # Pass 1: Crisp white sticker outline
    $g.FillPolygon([System.Drawing.Brushes]::White, $e1)
    $g.DrawPolygon($wp, $e1)
    $g.FillPolygon([System.Drawing.Brushes]::White, $e2)
    $g.DrawPolygon($wp, $e2)
    $g.FillEllipse([System.Drawing.Brushes]::White, $head)
    $g.DrawEllipse($wp, $head)

    # Pass 2: Obsidian ink fill
    $g.FillPolygon($bodyBrush, $e1)
    $g.FillPolygon($bodyBrush, $e2)
    $g.FillEllipse($bodyBrush, $head)

    # Pass 3: Delicate golden-ringed eyes
    $g.DrawEllipse($eyePen, 9.0, 15.2, 5.0, 5.0)
    $g.DrawEllipse($eyePen, 18.0, 15.2, 5.0, 5.0)
    $g.FillEllipse($glintBrush, 10.6, 16.5, 1.4, 1.4)
    $g.FillEllipse($glintBrush, 19.6, 16.5, 1.4, 1.4)

    $ms = New-Object System.IO.MemoryStream
    $bmp.Save($ms, [System.Drawing.Imaging.ImageFormat]::Png)
    $bytes = $ms.ToArray()

    $ms.Dispose(); $glintBrush.Dispose(); $eyePen.Dispose(); $bodyBrush.Dispose(); $wp.Dispose(); $g.Dispose(); $bmp.Dispose()
    return ,$bytes
}

$sizes = @(16, 32, 48, 256)
$pngs = @()
foreach ($sz in $sizes) {
    $pngs += ,(New-CatIconPng $sz)
}

$fs = [System.IO.File]::Create($IcoPath)
$bw = New-Object System.IO.BinaryWriter($fs)
# ICONDIR header
$bw.Write([uint16]0)
$bw.Write([uint16]1)
$bw.Write([uint16]$sizes.Count)

$offset = 6 + 16 * $sizes.Count
for ($i = 0; $i -lt $sizes.Count; $i++) {
    $sz = $sizes[$i]
    $data = $pngs[$i]
    $bw.Write([byte]($(if ($sz -ge 256) { 0 } else { $sz })))
    $bw.Write([byte]($(if ($sz -ge 256) { 0 } else { $sz })))
    $bw.Write([byte]0)
    $bw.Write([byte]0)
    $bw.Write([uint16]1)
    $bw.Write([uint16]32)
    $bw.Write([uint32]$data.Length)
    $bw.Write([uint32]$offset)
    $offset += $data.Length
}
foreach ($data in $pngs) {
    $bw.Write($data)
}
$bw.Dispose(); $fs.Dispose()

$LaughFile = Join-Path $Root 'assets\FrogLaugh.wav'
$Views = Join-Path $Root "assets\FrogViews.png"
$DoroViews = Join-Path $Root "assets\DoroViews.png"
$PoseFile = Join-Path $Root "assets\FrogPoses.png"
$FrameFile = Join-Path $Root "assets\FrogLaugh.png"
$Sources = Get-ChildItem -Path $SrcDir -Filter '*.cs' -File -Recurse | Sort-Object FullName | ForEach-Object { $_.FullName }
$PawSounds = Get-ChildItem -LiteralPath (Join-Path $Root 'assets\PawCursor') -Filter '*.wav' -File | Sort-Object Name | ForEach-Object {
    "/resource:$($_.FullName),$($_.Name)"
}
$PhoebeSounds = 'PhoebeWow.wav','PhoebeChirp.wav','PhoebeBa.wav' | ForEach-Object {
    $clip = Join-Path $Root "assets\Phoebe\$_"
    "/resource:$clip,$_"
}
$DoroSounds = 'Hello','Reply','Cheer','Orange','Soft' | ForEach-Object {
    $name = "Doro$_.wav"
    $clip = Join-Path $Root "assets\Doro\$name"
    "/resource:$clip,$name"
}
$SongbaoAssets = Get-ChildItem -LiteralPath (Join-Path $Root 'assets\Songbao') -File | Where-Object {
    $_.Extension -in '.wav','.mesh','.png'
} | Sort-Object Name | ForEach-Object { "/resource:$($_.FullName),$($_.Name)" }
$NuoArt = Join-Path $Root 'assets\Nuonuo\Reference.gif'
$NuoSounds = 'Call','Bright','Gentle','Sleepy','Excited','Long','Ask','Surprise','Curious','Quiet' | ForEach-Object {
    $name = "Nuonuo$_.wav"
    $clip = Join-Path $Root "assets\Nuonuo\$name"
    "/resource:$clip,$name"
}
$PawLicense = Join-Path $Root 'PawCursor.LICENSE.txt'
$License = Join-Path $Root 'LICENSE'

& $Csc `
    /nologo `
    /target:winexe `
    /unsafe /optimize+ `
    /platform:anycpu `
    /codepage:65001 /utf8output `
    "/resource:$LaughFile,CatCursorWin.FrogLaugh.wav" `
    /win32icon:$IcoPath `
    /out:$OutExe `
    "/resource:$Views,CatCursorWin.FrogViews.png" "/resource:$DoroViews,CatCursorWin.DoroViews.png" `
    "/resource:$PoseFile,CatCursorWin.FrogPoses.png" `
    "/resource:$FrameFile,CatCursorWin.FrogLaugh.png" `
    /reference:System.dll `
    /reference:System.Drawing.dll `
    /reference:System.Windows.Forms.dll `
    "/resource:$PawLicense,PawCursor.LICENSE.txt" `
    "/resource:$License,CatCursorWin.LICENSE.txt" `
    @SongbaoAssets @PawSounds @PhoebeSounds @DoroSounds @NuoSounds "/resource:$NuoArt,Nuonuo.gif" `
    $Sources

if ($LASTEXITCODE -ne 0) {
    throw "Compilation failed with exit code $LASTEXITCODE"
}

if ($Test) {
    $testExe = Join-Path ([IO.Path]::GetTempPath()) ("CatCursorTests-" + [guid]::NewGuid().ToString("N") + ".exe")
    try {
        & $Csc /nologo /target:exe /main:CatCursorWin.CompanionTests /unsafe /optimize+ /platform:anycpu `
            /codepage:65001 /utf8output "/out:$testExe" `
            "/resource:$LaughFile,CatCursorWin.FrogLaugh.wav" "/resource:$Views,CatCursorWin.FrogViews.png" "/resource:$DoroViews,CatCursorWin.DoroViews.png" `
            "/resource:$PoseFile,CatCursorWin.FrogPoses.png" "/resource:$FrameFile,CatCursorWin.FrogLaugh.png" `
            "/resource:$PawLicense,PawCursor.LICENSE.txt" "/resource:$License,CatCursorWin.LICENSE.txt" `
            @SongbaoAssets @PawSounds @PhoebeSounds @DoroSounds @NuoSounds "/resource:$NuoArt,Nuonuo.gif" @Sources (Join-Path $Root 'tests\CompanionTests.cs') (Join-Path $Root 'tests\SongbaoRollTests.cs') (Join-Path $Root 'tools\SongbaoPreview.cs')
        if ($LASTEXITCODE -ne 0) { throw "Test compilation failed" }
        & $testExe $OutExe
        if ($LASTEXITCODE -ne 0) { throw "Regression test failed ($LASTEXITCODE)" }
    } finally {
        if (Test-Path -LiteralPath $testExe) { Remove-Item -LiteralPath $testExe -Force }
    }
}

$Info = Get-Item $OutExe
Write-Host ("Built successfully: {0} ({1:N1} KB)" -f $Info.FullName, ($Info.Length / 1KB))
