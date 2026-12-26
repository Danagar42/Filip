$ErrorActionPreference = "Stop"

$root = Split-Path -Parent $MyInvocation.MyCommand.Path
Set-Location $root

$csc = "$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
if (-not (Test-Path $csc)) {
    $csc = "$env:WINDIR\Microsoft.NET\Framework\v4.0.30319\csc.exe"
}
if (-not (Test-Path $csc)) {
    throw "Could not find csc.exe (.NET Framework 4.x compiler)."
}

$appSources = Get-ChildItem -Path $root -Filter "*.cs" | ForEach-Object { $_.FullName }

Write-Host "Building FrenchiePet.exe..."
& $csc `
    /nologo `
    /target:winexe `
    /optimize+ `
    /platform:anycpu `
    /utf8output `
    /out:"$root\FrenchiePet.exe" `
    /win32icon:"$root\frenchie.ico" `
    /win32manifest:"$root\app.manifest" `
    /resource:"$root\frenchie_sheet.png,frenchie_sheet.png" `
    /resource:"$root\animations.json,animations.json" `
    /resource:"$root\balance.json,balance.json" `
    /reference:System.dll `
    /reference:System.Drawing.dll `
    /reference:System.Windows.Forms.dll `
    /reference:System.Runtime.Serialization.dll `
    $appSources

if ($LASTEXITCODE -ne 0) {
    throw "FrenchiePet.exe compilation failed with exit code $LASTEXITCODE"
}

$testExe = Join-Path $env:TEMP "FrenchiePetTests.exe"
$testSources = @($appSources | Where-Object {
    (Split-Path $_ -Leaf) -ne "Program.cs" -and
    (Split-Path $_ -Leaf) -ne "AssemblyInfo.cs"
}) + @("$root\Tests\PetTests.cs")

Write-Host "Building and running tests..."
& $csc `
    /nologo `
    /target:exe `
    /optimize+ `
    /platform:anycpu `
    /utf8output `
    /out:"$testExe" `
    /resource:"$root\animations.json,animations.json" `
    /resource:"$root\balance.json,balance.json" `
    /reference:System.dll `
    /reference:System.Drawing.dll `
    /reference:System.Windows.Forms.dll `
    /reference:System.Runtime.Serialization.dll `
    $testSources

if ($LASTEXITCODE -ne 0) {
    throw "Test compilation failed with exit code $LASTEXITCODE"
}

& $testExe
if ($LASTEXITCODE -ne 0) {
    throw "Tests failed with exit code $LASTEXITCODE"
}

Write-Host "Build and tests succeeded."
