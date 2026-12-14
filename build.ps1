param(
    [switch]$SmokeTest,
    [switch]$Run
)

$ErrorActionPreference = "Stop"
$Root = Split-Path -Parent $MyInvocation.MyCommand.Path
Set-Location $Root

if (-not (Test-Path "assets\images\hero_idle.png") -or -not (Test-Path "assets\audio\bgm_overworld.wav")) {
    Write-Host "Generating visual and audio assets..."
    python tools\generate_assets.py
}

$msbuild = "C:\Windows\Microsoft.NET\Framework64\v4.0.30319\MSBuild.exe"
$exePath = Join-Path $Root "bin\Release\SuperMarioClone.exe"

if (Test-Path $msbuild) {
    Write-Host "Building SuperMarioClone.csproj with MSBuild..."
    & $msbuild SuperMarioClone.csproj /p:Configuration=Release /verbosity:minimal
    if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }
} else {
    Write-Host "MSBuild not found, building with csc.exe..."
    $csc = "C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
    New-Item -ItemType Directory -Force -Path "bin\Release\assets\images" | Out-Null
    New-Item -ItemType Directory -Force -Path "bin\Release\assets\audio" | Out-Null
    Copy-Item "assets\images\*.png" "bin\Release\assets\images\" -Force
    Copy-Item "assets\audio\*.wav" "bin\Release\assets\audio\" -Force
    & $csc /target:winexe /optimize+ /out:$exePath /r:System.Drawing.dll /r:System.Windows.Forms.dll src\*.cs
    if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }
}

Write-Host "Build succeeded: $exePath"

if ($SmokeTest) {
    Write-Host "Running smoke test..."
    & $exePath --smoke-test
    if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }
}

if ($Run) {
    Write-Host "Launching SuperMarioClone.exe..."
    Start-Process -FilePath $exePath -WorkingDirectory (Split-Path $exePath)
}
