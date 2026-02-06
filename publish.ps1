param(
  [ValidateSet("win-x64")]
  [string]$Rid = "win-x64",
  [switch]$CreateDesktopShortcut,
  [switch]$CreateStartMenuShortcut
)

$ErrorActionPreference = "Stop"

$project = Join-Path $PSScriptRoot "src\SmartFileOrganizer.App\SmartFileOrganizer.App.csproj"
$dist = Join-Path $PSScriptRoot "dist\$Rid"

if (Test-Path $dist) {
  Remove-Item $dist -Recurse -Force
}
New-Item -ItemType Directory -Path $dist | Out-Null

dotnet publish $project -c Release -r $Rid `
  -p:PublishProfile=WinX64_SingleFile `
  -p:PublishDir="$dist\" `
  --self-contained true

Write-Host ""
Write-Host "Publish complete."
Write-Host "EXE: $dist\SmartFileOrganizer.App.exe"
Write-Host "Config: $dist\config\config.json"

function New-Shortcut([string]$LinkPath) {
  $wsh = New-Object -ComObject WScript.Shell
  $s = $wsh.CreateShortcut($LinkPath)
  $s.TargetPath = Join-Path $dist "SmartFileOrganizer.App.exe"
  $s.WorkingDirectory = $dist
  $s.Description = "SmartFileOrganizerPro"
  $s.IconLocation = ($s.TargetPath + ",0")
  $s.Save()
}

if ($CreateDesktopShortcut) {
  $desktop = [Environment]::GetFolderPath("Desktop")
  $lnk = Join-Path $desktop "SmartFileOrganizerPro.lnk"
  New-Shortcut $lnk
  Write-Host "Desktop shortcut created: $lnk"
}

if ($CreateStartMenuShortcut) {
  $programs = Join-Path $env:APPDATA "Microsoft\Windows\Start Menu\Programs"
  $lnk = Join-Path $programs "SmartFileOrganizerPro.lnk"
  New-Shortcut $lnk
  Write-Host "Start Menu shortcut created: $lnk"
}


