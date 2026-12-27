$ErrorActionPreference = 'Stop'
$Root = Split-Path -Parent $PSScriptRoot
$Out = Join-Path $Root 'release\nuonuo'
$Art = Join-Path $Root 'assets\Nuonuo\Reference.gif'
$Csc = "$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
$Sources = Get-ChildItem -LiteralPath (Join-Path $Root 'src') -Recurse -File -Filter '*.cs' | ForEach-Object FullName
New-Item -Path $Out -ItemType Directory -Force | Out-Null
Push-Location -LiteralPath $Out
try {
    & $Csc /nologo /optimize+ /unsafe /codepage:65001 /utf8output /target:exe /main:CatCursorWin.ExportNuonuo /out:ExportNuonuo.exe "/resource:$Art,Nuonuo.gif" @Sources (Join-Path $PSScriptRoot 'ExportNuonuo.cs')
    if ($LASTEXITCODE -ne 0) { throw 'Could not compile Nuonuo exporter' }
    & .\ExportNuonuo.exe
    if ($LASTEXITCODE -ne 0) { throw 'Could not bake the bind pose' }
    & python -X utf8 (Join-Path $PSScriptRoot 'nuonuo-glb.py')
    if ($LASTEXITCODE -ne 0) { throw 'GLB export needs Python and NumPy' }
    Get-Item -LiteralPath .\Nuonuo.glb | Select-Object FullName, Length
} finally {
    Pop-Location
}
