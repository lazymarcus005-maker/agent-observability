#!/usr/bin/env bash
set -euo pipefail

if ! command -v dotnet >/dev/null 2>&1; then
  echo "dotnet is required but was not found in PATH." >&2
  exit 1
fi

export TRACE_HUB_TOKEN="${TRACE_HUB_TOKEN:-local-dev-token}"
export TRACE_HUB_PORT="${TRACE_HUB_PORT:-5057}"

echo "Starting Agent Trace Hub on http://localhost:${TRACE_HUB_PORT}"
dotnet run --project ./src/TraceHub.Api/TraceHub.Api.csproj

