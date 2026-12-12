$ErrorActionPreference = 'Stop'
Push-Location $PSScriptRoot
try {
    $compiler = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
    if (!(Test-Path -LiteralPath $compiler)) { $compiler = Join-Path $env:WINDIR 'Microsoft.NET\Framework\v4.0.30319\csc.exe' }
    & $compiler /nologo /codepage:65001 /out:dist\Regression.exe /reference:dist\OrbitAtlas.exe tests\Regression.cs
    if ($LASTEXITCODE -ne 0) { throw 'Regression build failed' }
    & .\dist\Regression.exe
    if ($LASTEXITCODE -ne 0) { throw 'Regression failed' }
    & $compiler /nologo /codepage:65001 /define:SETUP /out:dist\UpdateRegression.exe /reference:System.Net.Http.dll /reference:System.Web.Extensions.dll /reference:Microsoft.CSharp.dll /resource:dist\OrbitAtlas.exe,desktop /resource:dist\program.sha256,checksum src\Version.cs src\Desktop.cs src\OnlineUpdate.cs setup\Deployment.cs tests\UpdateRegression.cs
    if ($LASTEXITCODE -ne 0) { throw 'Update regression build failed' }
    & .\dist\UpdateRegression.exe
    if ($LASTEXITCODE -ne 0) { throw 'Update regression failed' }
} finally { Pop-Location }
