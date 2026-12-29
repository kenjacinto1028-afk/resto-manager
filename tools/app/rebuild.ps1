# Rebuilds the double-click app from the newest version of the game.
#   -NoUpdate : build what is in this folder without fetching anything from GitHub
param([switch]$NoUpdate)

$ErrorActionPreference = 'Stop'
$root = (Resolve-Path "$PSScriptRoot\..\..").Path
$builds = Join-Path $root 'Builds'
$app = Join-Path $builds 'Isometric Cafe'
$new = Join-Path $builds 'New'
$log = Join-Path $builds 'build.log'

function Stop-WithMessage([string]$text) { Write-Host "`n$text" -ForegroundColor Yellow; exit 1 }

$running = Get-Process 'Isometric Cafe' -ErrorAction SilentlyContinue | Where-Object { $_.Path -and $_.Path.StartsWith($app) }
if ($running) { Stop-WithMessage 'The game is open. Close it, then run this again.' }

$version = ((Get-Content "$root\ProjectSettings\ProjectVersion.txt" -TotalCount 1) -split ' ')[1]
$unity = "C:\Program Files\Unity\Hub\Editor\$version\Editor\Unity.exe"
if (-not (Test-Path $unity)) { Stop-WithMessage "Unity $version is not installed. Install it in Unity Hub, then run this again." }

$lock = "$root\Temp\UnityLockfile"
if (Test-Path $lock) {
    try { Remove-Item $lock -ErrorAction Stop } catch { Stop-WithMessage 'This folder is open in Unity. Close that Unity window, then run this again.' }
}

if (-not $NoUpdate) {
    Write-Host 'Getting the newest version...'
    $ErrorActionPreference = 'Continue'
    git -C $root checkout --quiet -- ProjectSettings/ProjectVersion.txt
    git -C $root fetch --quiet
    # these build files may have been added here by hand before they reached GitHub: identical copies would block the update
    foreach ($file in (git -C $root ls-files --others --exclude-standard)) {
        $theirs = git -C $root rev-parse --quiet --verify "origin/main:$file"
        if ($theirs -and $theirs -eq (git -C $root hash-object $file)) { Remove-Item -LiteralPath (Join-Path $root $file) }
    }
    git -C $root pull --ff-only --quiet
    if ($LASTEXITCODE -ne 0) { Write-Host 'Could not update, so this builds the version already here.' -ForegroundColor Yellow }
    $ErrorActionPreference = 'Stop'
}

Write-Host 'Building the app. This takes a few minutes, longer the first time...'
New-Item -ItemType Directory -Force $builds | Out-Null
if (Test-Path $new) { Remove-Item $new -Recurse -Force }
$env:CAFE_BUILD_DIR = $new
$p = Start-Process $unity -ArgumentList "-batchmode -quit -projectPath `"$root`" -executeMethod Cafe.EditorTools.BuildApp.Build -logFile `"$log`"" -PassThru -Wait
if ($p.ExitCode -ne 0 -or -not (Test-Path "$new\Isometric Cafe.exe")) {
    Stop-WithMessage "The build did not work, so your old app was left as it was.`nSend this file to Claude: $log"
}

if (Test-Path $app) { Remove-Item $app -Recurse -Force }
Rename-Item $new 'Isometric Cafe'
Write-Host "`nDone. Start the game with the 'Isometric Cafe' icon on your desktop." -ForegroundColor Green
