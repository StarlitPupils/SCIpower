$ErrorActionPreference = 'Stop'
Push-Location $PSScriptRoot
try {
    $program = Get-Item -LiteralPath 'dist\SCIpower.exe'
    $tag = $program.VersionInfo.ProductVersion
    if ($tag -notmatch '^v\d+\.\d+\.\d+$') { throw 'Missing product version' }
    $notes = Get-Item -LiteralPath "releases\$tag.md"
    $zipName = "SCIpower-$tag-windows.zip"
    $zipPath = Join-Path 'dist' $zipName
    Compress-Archive -LiteralPath @($program.FullName, 'README.md', 'README.en.md', 'cross-subject.png', 'subjects.png', 'textbooks.png', $notes.FullName) -DestinationPath $zipPath -Force
    $digest = (Get-FileHash -Algorithm SHA256 -LiteralPath $zipPath).Hash.ToLowerInvariant()
    Set-Content -LiteralPath 'dist\SHA256SUMS.txt' -Encoding Ascii -Value "$digest  $zipName"
    Get-Item -LiteralPath $zipPath,'dist\SHA256SUMS.txt' | Select-Object FullName,Length
} finally { Pop-Location }
