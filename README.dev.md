# README สำหรับนักพัฒนา

## เป้าหมายการออกแบบ

โปรเจ็กต์นี้สร้าง MVP สำหรับ trace พฤติกรรมที่สังเกตได้ของ Claude Code ผ่าน HTTP hooks โดยจงใจไม่อ้างว่าเก็บ hidden reasoning หรือ chain-of-thought

## Architecture

```mermaid
flowchart TD
    Hooks["Claude Code hooks"] --> Api["TraceHub.Api"]
    Api --> Redactor["Redactor"]
    Api --> Policy["PolicyEvaluator"]
    Api --> Store["JsonlTraceStore"]
    Store --> Jsonl["data/trace-events.jsonl"]
    Api --> Dashboard["wwwroot/index.html"]
```

## Repository structure

- `src/TraceHub.Api` เป็น .NET 8 Minimal API
- `src/TraceHub.Api/Domain` เก็บ domain records
- `src/TraceHub.Api/Services` เก็บ redaction, policy, storage
- `src/TraceHub.Api/wwwroot` เก็บ dashboard
- `configs/claude` เก็บตัวอย่าง settings
- `scripts` เก็บ start/install/uninstall scripts
- `docs/architecture.md` เก็บเอกสารภาพรวมเชิงระบบ

## API contract

- `GET /health` คืนสถานะ service
- `POST /api/hooks/claude` รับ Claude Code hook payload
- `GET /api/sessions?limit=50` คืน session ล่าสุด
- `GET /api/events?sessionId=...&limit=200` คืน timeline events

## Normalized schema

`NormalizedTraceEvent` มี field หลักดังนี้:

- `id`
- `provider`
- `product`
- `source`
- `sessionId`
- `cwd`
- `hookEventName`
- `toolName`
- `phase`
- `eventType`
- `status`
- `riskLevel`
- `summary`
- `payload`
- `timestampUtc`

## Hook event mapping

- `SessionStart` -> `session.started`
- `UserPromptSubmit` -> `user.prompt.submitted`
- `PreToolUse` -> `tool.use.requested`
- `PermissionRequest` -> `permission.requested`
- `PostToolUse` -> `tool.use.succeeded`
- `PostToolUseFailure` -> `tool.use.failed`
- `Stop` -> `turn.completed`
- `StopFailure` -> `turn.failed`
- `PreCompact` -> `context.compaction.requested`
- `PostCompact` -> `context.compaction.completed`

## Policy evaluator design

- enforce เฉพาะ `PreToolUse`
- block เฉพาะ shell tools เช่น `Bash`, `bash`, `Shell`, `shell`
- ถ้าคำสั่งเข้ากลุ่มเสี่ยง เช่น `rm -rf`, `terraform destroy`, `git reset --hard` จะคืน deny
- allowed shell commands ได้ `riskLevel = medium`

## Redactor design

- ทำงานกับ raw JSON string ก่อน persist
- ใช้ regex เพื่อกลบ bearer token, api key, password, env-style secret, AWS key, GitHub token, OpenAI/Anthropic keys
- email ถูกแทนด้วย `[EMAIL_REDACTED]`
- เบอร์โทรไทยที่ชัดเจนถูกแทนด้วย `[PHONE_REDACTED]`

## JSONL storage design

- append one line per event
- เก็บที่ `data/trace-events.jsonl`
- อ่านกลับมาจัดกลุ่ม session ใน memory
- ใช้ `SemaphoreSlim` เพื่อควบคุม concurrent read/write ใน process เดียว

## Dashboard design

- หน้าเดียว ไม่มี frontend build step
- แสดง health, sessions, timeline, event detail
- ใช้สีเตือนความเสี่ยงให้ high-risk มองเห็นได้ชัด

## Extension points

- add DB store: แยก storage abstraction เพิ่มได้ภายหลัง
- add OTel export: ส่งต่อ event ไป observability backend ภายนอก
- add policy config file: ย้าย regex/rules ไปไฟล์ config
- add Git diff collector: เก็บบริบท diff หรือ changed files เพิ่ม
- add auth/RBAC: ป้องกัน dashboard และ APIs เมื่อจะใช้งานหลายคน

## Testing checklist

- build ผ่าน
- container run ได้ที่ `http://localhost:5057`
- `GET /health` ตอบ `ok`
- `POST /api/hooks/claude` ที่ token ถูกต้องตอบ `{}` สำหรับ event ปกติ
- `PreToolUse` ที่เสี่ยงตอบ deny
- `/api/sessions` และ `/api/events` อ่านข้อมูลได้
- dashboard แสดง session และ payload ที่ redact แล้ว

## Acceptance criteria

- endpoint คงที่ตาม prompt
- redaction เกิดก่อน persistence
- risky bash command ถูก deny
- scripts มีครบทั้ง Windows และ macOS/Linux
- docs ครบและอธิบาย MVP ชัด

## Known limitations

- storage ยังเป็น local JSONL ไม่เหมาะกับ workload สูง
- redaction แบบ regex มีโอกาส false positive/false negative
- install/uninstall scripts ของ MVP ใช้แนว overwrite พร้อม backup ไม่ได้ merge แบบละเอียด
- environment นี้ไม่มี `dotnet` บน host จึงต้องใช้ Docker สำหรับการ build/run จริง

## Future roadmap

- เพิ่ม structured config สำหรับ policies
- เพิ่ม retention/rotation ของ JSONL
- เพิ่ม session search/filter
- เพิ่ม export adapters
- เพิ่ม dashboard auth

