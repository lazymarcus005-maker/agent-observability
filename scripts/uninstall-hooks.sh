#!/usr/bin/env bash
set -euo pipefail

CLAUDE_DIR="${HOME}/.claude"
SETTINGS_FILE="${CLAUDE_DIR}/settings.json"
BACKUP_FILE="${CLAUDE_DIR}/settings.backup.$(date +%Y%m%d%H%M%S).json"

mkdir -p "${CLAUDE_DIR}"

if [[ -f "${SETTINGS_FILE}" ]]; then
  cp "${SETTINGS_FILE}" "${BACKUP_FILE}"
  echo "Backup created at ${BACKUP_FILE}"
fi

cat > "${SETTINGS_FILE}" <<'JSON'
{
  "hooks": {}
}
JSON

echo "Hook settings removed from ${SETTINGS_FILE}"

