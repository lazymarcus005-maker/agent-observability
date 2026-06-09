$ErrorActionPreference = "Stop"

$ClaudeDir = Join-Path $HOME ".claude"
$SettingsFile = Join-Path $ClaudeDir "settings.json"
$BackupFile = Join-Path $ClaudeDir ("settings.backup.{0}.json" -f (Get-Date -Format "yyyyMMddHHmmss"))

New-Item -ItemType Directory -Path $ClaudeDir -Force | Out-Null

if (Test-Path $SettingsFile) {
    Copy-Item $SettingsFile $BackupFile -Force
    Write-Host "Backup created at $BackupFile"
}

@'
{
  "hooks": {}
}
'@ | Set-Content -Path $SettingsFile -Encoding UTF8

Write-Host "Hook settings removed from $SettingsFile"

