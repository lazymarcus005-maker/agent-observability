$ErrorActionPreference = "Stop"

$ClaudeDir = Join-Path $HOME ".claude"
$SettingsFile = Join-Path $ClaudeDir "settings.json"
$BackupFile = $null
$Endpoint = if ($env:TRACE_HUB_ENDPOINT) { $env:TRACE_HUB_ENDPOINT } else { "http://localhost:5057/api/hooks/claude" }
$Token = if ($env:TRACE_HUB_TOKEN) { $env:TRACE_HUB_TOKEN } else { "local-dev-token" }

New-Item -ItemType Directory -Path $ClaudeDir -Force | Out-Null

if (Test-Path $SettingsFile) {
    $BackupFile = Join-Path $ClaudeDir ("settings.backup.{0}.json" -f (Get-Date -Format "yyyyMMddHHmmss"))
    Copy-Item $SettingsFile $BackupFile -Force
}

$json = @"
{
  "allowedHttpHookUrls": [
    "http://localhost:5057/*"
  ],
  "hooks": {
    "SessionStart": [{ "matcher": "*", "hooks": [{ "type": "http", "url": "$Endpoint", "headers": { "Authorization": "Bearer $Token" } }] }],
    "UserPromptSubmit": [{ "matcher": "*", "hooks": [{ "type": "http", "url": "$Endpoint", "headers": { "Authorization": "Bearer $Token" } }] }],
    "PreToolUse": [{ "matcher": "*", "hooks": [{ "type": "http", "url": "$Endpoint", "headers": { "Authorization": "Bearer $Token" } }] }],
    "PermissionRequest": [{ "matcher": "*", "hooks": [{ "type": "http", "url": "$Endpoint", "headers": { "Authorization": "Bearer $Token" } }] }],
    "PostToolUse": [{ "matcher": "*", "hooks": [{ "type": "http", "url": "$Endpoint", "headers": { "Authorization": "Bearer $Token" } }] }],
    "PostToolUseFailure": [{ "matcher": "*", "hooks": [{ "type": "http", "url": "$Endpoint", "headers": { "Authorization": "Bearer $Token" } }] }],
    "Stop": [{ "matcher": "*", "hooks": [{ "type": "http", "url": "$Endpoint", "headers": { "Authorization": "Bearer $Token" } }] }],
    "StopFailure": [{ "matcher": "*", "hooks": [{ "type": "http", "url": "$Endpoint", "headers": { "Authorization": "Bearer $Token" } }] }],
    "PreCompact": [{ "matcher": "*", "hooks": [{ "type": "http", "url": "$Endpoint", "headers": { "Authorization": "Bearer $Token" } }] }],
    "PostCompact": [{ "matcher": "*", "hooks": [{ "type": "http", "url": "$Endpoint", "headers": { "Authorization": "Bearer $Token" } }] }]
  }
}
"@

$json | Set-Content -Path $SettingsFile -Encoding UTF8

Write-Host "Claude Code hook settings installed at $SettingsFile"
if ($BackupFile) {
    Write-Host "Backup created at $BackupFile"
}
Write-Host "Next steps:"
Write-Host "1. Start Trace Hub API."
Write-Host "2. Run Claude Code."
Write-Host "3. Check /hooks inside Claude Code."
Write-Host "4. Open http://localhost:5057 in your browser."

