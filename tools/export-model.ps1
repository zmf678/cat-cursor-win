$ErrorActionPreference = 'Stop'
$Root = Split-Path -Parent $PSScriptRoot
$Out = Join-Path $Root 'release\model'
$Views = Join-Path $Root 'assets\DoroViews.png'
$Csc = "$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
$Sources = Get-ChildItem -LiteralPath (Join-Path $Root 'src') -Recurse -File -Filter '*.cs' | ForEach-Object FullName
New-Item -Path $Out -ItemType Directory -Force | Out-Null
Push-Location -LiteralPath $Out
try {
    & $Csc /nologo /optimize+ /unsafe /codepage:65001 /utf8output /target:exe /main:CatCursorWin.ExportDoro /out:ExportDoro.exe "/resource:$Views,CatCursorWin.DoroViews.png" @Sources (Join-Path $PSScriptRoot 'ExportDoro.cs')
    if ($LASTEXITCODE -ne 0) { throw 'Could not build neutral-pose exporter' }
    & .\ExportDoro.exe
    if ($LASTEXITCODE -ne 0) { throw 'Could not bake mesh data' }
    & python -X utf8 (Join-Path $PSScriptRoot 'model-glb.py')
    if ($LASTEXITCODE -ne 0) { throw 'GLB export needs Python with NumPy and SciPy' }
    Get-Item -LiteralPath 'Doro-v2.6.1.glb' | Select-Object FullName, Length
} finally {
    Pop-Location
}
