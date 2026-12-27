$ErrorActionPreference = 'Stop'

$here = Split-Path -Parent $MyInvocation.MyCommand.Path
Set-Location -LiteralPath $here

$cscCandidates = @(
    (Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'),
    (Join-Path $env:WINDIR 'Microsoft.NET\Framework\v4.0.30319\csc.exe')
)
$csc = $cscCandidates | Where-Object { Test-Path -LiteralPath $_ } | Select-Object -First 1
if (-not $csc) {
    throw 'Cannot find the .NET Framework 4.x C# compiler (csc.exe).'
}

$out = Join-Path $here 'DownloadSDKServerChecker.exe'
& $csc /nologo /target:winexe /optimize+ /platform:anycpu /codepage:65001 `
    '/win32manifest:app.manifest' '/win32icon:app.ico' `
    '/r:System.dll' '/r:System.Core.dll' '/r:System.Drawing.dll' '/r:System.Windows.Forms.dll' `
    "/out:$out" 'MainForm.cs'

if ($LASTEXITCODE -ne 0) {
    throw "csc.exe failed with exit code $LASTEXITCODE"
}

Write-Host "Built: $out"
