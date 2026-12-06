# Installs the Firebase Unity SDK into this game's Unity project (the SDK is too big for git).
# Run once on every computer after cloning, with Unity CLOSED:
#   powershell -ExecutionPolicy Bypass -File tools\install-firebase.ps1
param(
    [string]$SdkVersion = '13.10.0',
    [string]$UnityVersion = '6000.3.18f1'
)
$ErrorActionPreference = 'Stop'

# --- per-game settings ---
$ProjectPath  = Join-Path $PSScriptRoot '..' | Resolve-Path
$Packages     = 'Analytics', 'RemoteConfig', 'Crashlytics', 'Auth', 'Firestore'
$DefineMethod = 'GameCloudDefineSetter.Refresh'
# -------------------------

$unity = "C:\Program Files\Unity\Hub\Editor\$UnityVersion\Editor\Unity.exe"
if (-not (Test-Path $unity)) { throw "Unity $UnityVersion not found at $unity (install it from Unity Hub)." }
if (Get-CimInstance Win32_Process -Filter "Name='Unity.exe'" | Where-Object { $_.CommandLine -match [regex]::Escape($ProjectPath.Path.Replace('\', '/')) -or $_.CommandLine -match [regex]::Escape($ProjectPath.Path) }) {
    throw 'Close this project in Unity first.'
}

$cache = Join-Path $env:LOCALAPPDATA "FirebaseUnitySdk\$SdkVersion"
New-Item -ItemType Directory -Force $cache | Out-Null
$zip = Join-Path $cache "firebase_unity_sdk_$SdkVersion.zip"
if (-not (Test-Path $zip)) {
    Write-Host "Downloading Firebase Unity SDK $SdkVersion (~1.2 GB, once per computer)..."
    curl.exe -L --fail -o $zip "https://dl.google.com/firebase/sdk/unity/firebase_unity_sdk_$SdkVersion.zip"
    if ($LASTEXITCODE -ne 0) { Remove-Item $zip -ErrorAction SilentlyContinue; throw 'Download failed.' }
}

Add-Type -AssemblyName System.IO.Compression.FileSystem
$z = [IO.Compression.ZipFile]::OpenRead($zip)
try {
    foreach ($p in $Packages) {
        $pkg = Join-Path $cache "Firebase$p.unitypackage"
        if (-not (Test-Path $pkg)) {
            [IO.Compression.ZipFileExtensions]::ExtractToFile($z.GetEntry("firebase_unity_sdk/Firebase$p.unitypackage"), $pkg, $true)
        }
    }
} finally { $z.Dispose() }

function Invoke-Unity([string[]]$extra, [string]$name) {
    $log = Join-Path $cache "$name.log"
    $argList = @('-batchmode', '-quit', '-nographics', '-projectPath', "`"$($ProjectPath.Path)`"", '-logFile', "`"$log`"") + $extra
    $proc = Start-Process $unity -ArgumentList $argList -Wait -PassThru
    if ($proc.ExitCode -ne 0) { throw "Unity step '$name' failed - see $log" }
}

foreach ($p in $Packages) {
    Write-Host "Importing Firebase $p..."
    Invoke-Unity @('-importPackage', "`"$(Join-Path $cache "Firebase$p.unitypackage")`"") "import_$p"
}
Write-Host 'Turning on FIREBASE_ENABLED...'
Invoke-Unity @('-executeMethod', $DefineMethod) 'define'
Write-Host 'Compiling...'
Invoke-Unity @() 'compile'
Write-Host 'Done. Open the project in Unity.'
