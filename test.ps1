$ErrorActionPreference = 'Stop'
Push-Location $PSScriptRoot
try {
    $compiler = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
    if (!(Test-Path -LiteralPath $compiler)) { $compiler = Join-Path $env:WINDIR 'Microsoft.NET\Framework\v4.0.30319\csc.exe' }
    & $compiler /nologo /codepage:65001 /out:dist\Regression.exe /reference:dist\SCIpower.exe tests\Regression.cs
    if ($LASTEXITCODE -ne 0) { throw 'Regression build failed' }
    & .\dist\Regression.exe
    if ($LASTEXITCODE -ne 0) { throw 'Regression failed' }
} finally { Pop-Location }
