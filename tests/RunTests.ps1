$ErrorActionPreference = 'Stop'
$src = Join-Path $PSScriptRoot '..\src'
$exe = Join-Path $env:TEMP ("StampU-tests-" + [guid]::NewGuid() + ".exe")
try {
    & "$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\csc.exe" /nologo /out:"$exe" "$PSScriptRoot\Tests.cs" "$src\Logic.cs" "$src\Fields.cs" "$src\Frames.cs"
    if ($LASTEXITCODE) { throw 'Test build failed' }
    & $exe
    if ($LASTEXITCODE) { throw 'Tests failed' }
} finally {
    if (Test-Path -LiteralPath $exe) { Remove-Item -LiteralPath $exe }
}
