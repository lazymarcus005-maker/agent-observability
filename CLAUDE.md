# Agent Trace Hub Project Instructions

This repository implements a Claude Code-only decision tracing system.

When changing code:
- Keep the public hook endpoint stable: `POST /api/hooks/claude`.
- Do not log raw secrets or Authorization headers.
- Preserve the JSONL MVP storage unless explicitly migrating to a database.
- Add policy checks in `PolicyEvaluator` and redaction checks in `Redactor`.
- Keep setup scripts idempotent for Windows PowerShell and macOS/Linux Bash.
- Validate with `dotnet build` before finalizing.

Additional guidance:
- Keep the dashboard dependency-free and served from `wwwroot`.
- Prefer additive schema changes to breaking API changes.
- Persist only redacted payloads.

