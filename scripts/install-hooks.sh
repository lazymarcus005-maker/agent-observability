#!/usr/bin/env bash
set -euo pipefail

CLAUDE_DIR="${HOME}/.claude"
SETTINGS_FILE="${CLAUDE_DIR}/settings.json"
BACKUP_FILE=""
ENDPOINT="${TRACE_HUB_ENDPOINT:-http://localhost:5057/api/hooks/claude}"
TOKEN="${TRACE_HUB_TOKEN:-local-dev-token}"

mkdir -p "${CLAUDE_DIR}"

if [[ -f "${SETTINGS_FILE}" ]]; then
  BACKUP_FILE="${CLAUDE_DIR}/settings.backup.$(date +%Y%m%d%H%M%S).json"
  cp "${SETTINGS_FILE}" "${BACKUP_FILE}"
fi

cat > "${SETTINGS_FILE}" <<JSON
{
  "allowedHttpHookUrls": [
    "http://localhost:5057/*"
  ],
  "hooks": {
    "SessionStart": [{ "matcher": "*", "hooks": [{ "type": "http", "url": "${ENDPOINT}", "headers": { "Authorization": "Bearer ${TOKEN}" } }] }],
    "UserPromptSubmit": [{ "matcher": "*", "hooks": [{ "type": "http", "url": "${ENDPOINT}", "headers": { "Authorization": "Bearer ${TOKEN}" } }] }],
    "PreToolUse": [{ "matcher": "*", "hooks": [{ "type": "http", "url": "${ENDPOINT}", "headers": { "Authorization": "Bearer ${TOKEN}" } }] }],
    "PermissionRequest": [{ "matcher": "*", "hooks": [{ "type": "http", "url": "${ENDPOINT}", "headers": { "Authorization": "Bearer ${TOKEN}" } }] }],
    "PostToolUse": [{ "matcher": "*", "hooks": [{ "type": "http", "url": "${ENDPOINT}", "headers": { "Authorization": "Bearer ${TOKEN}" } }] }],
    "PostToolUseFailure": [{ "matcher": "*", "hooks": [{ "type": "http", "url": "${ENDPOINT}", "headers": { "Authorization": "Bearer ${TOKEN}" } }] }],
    "Stop": [{ "matcher": "*", "hooks": [{ "type": "http", "url": "${ENDPOINT}", "headers": { "Authorization": "Bearer ${TOKEN}" } }] }],
    "StopFailure": [{ "matcher": "*", "hooks": [{ "type": "http", "url": "${ENDPOINT}", "headers": { "Authorization": "Bearer ${TOKEN}" } }] }],
    "PreCompact": [{ "matcher": "*", "hooks": [{ "type": "http", "url": "${ENDPOINT}", "headers": { "Authorization": "Bearer ${TOKEN}" } }] }],
    "PostCompact": [{ "matcher": "*", "hooks": [{ "type": "http", "url": "${ENDPOINT}", "headers": { "Authorization": "Bearer ${TOKEN}" } }] }]
  }
}
JSON

echo "Claude Code hook settings installed at ${SETTINGS_FILE}"
if [[ -n "${BACKUP_FILE}" ]]; then
  echo "Backup created at ${BACKUP_FILE}"
fi
echo "Next steps:"
echo "1. Start Trace Hub API."
echo "2. Run Claude Code."
echo "3. Check /hooks inside Claude Code."
echo "4. Open http://localhost:5057 in your browser."

