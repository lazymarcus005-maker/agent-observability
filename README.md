# Agent Trace Hub for Claude Code

โปรเจ็กต์นี้คือระบบ MVP สำหรับเก็บ trace ของพฤติกรรมที่สังเกตได้จาก Claude Code ผ่าน HTTP hooks เช่น lifecycle event, การเรียก tool, policy allow/deny และ timeline ของ session

## สิ่งที่ระบบนี้เก็บ

- hook event จาก Claude Code
- user prompt submission event
- tool name
- tool input/output ที่ผ่านการ redact แล้ว
- policy decision
- session timeline

## สิ่งที่ระบบนี้ไม่เก็บ

- hidden chain-of-thought
- private reasoning ภายในโมเดล
- raw credentials ที่ตั้งใจจะเก็บไว้แบบไม่ redact

## ความต้องการเบื้องต้น

- .NET 8 SDK
- Claude Code
- Windows, macOS หรือ Linux

## Quick start บน Windows

1. เปิด PowerShell ในโฟลเดอร์โปรเจ็กต์
2. รัน `.\scripts\start-dev.ps1`
3. เปิดอีกหน้าต่างแล้วรัน `.\scripts\install-hooks.ps1`
4. เปิด Claude Code แล้วตรวจ `/hooks`
5. เปิด dashboard ที่ [http://localhost:5057](http://localhost:5057)

## Quick start บน macOS/Linux

1. ให้สิทธิ์ execute ถ้าจำเป็น: `chmod +x ./scripts/*.sh`
2. รัน `./scripts/start-dev.sh`
3. เปิดอีก terminal แล้วรัน `./scripts/install-hooks.sh`
4. เปิด Claude Code แล้วตรวจ `/hooks`
5. เปิด dashboard ที่ [http://localhost:5057](http://localhost:5057)

## ตรวจว่า hooks ถูกติดตั้งแล้ว

- ใช้คำสั่ง `/hooks` ใน Claude Code
- ควรเห็น HTTP hooks สำหรับ `SessionStart`, `UserPromptSubmit`, `PreToolUse`, `PermissionRequest`, `PostToolUse`, `PostToolUseFailure`, `Stop`, `StopFailure`, `PreCompact`, `PostCompact`

## Dashboard

- URL หลักคือ [http://localhost:5057](http://localhost:5057)
- หน้า dashboard จะแสดง health, sessions, timeline และ payload ที่ redact แล้ว

## ตัวอย่างคำสั่งเสี่ยงที่ถูก block

ตัวอย่าง payload นี้จะถูก deny:

```bash
curl -X POST http://localhost:5057/api/hooks/claude \
  -H "Authorization: Bearer local-dev-token" \
  -H "Content-Type: application/json" \
  -d '{"session_id":"test-session","cwd":"/repo","hook_event_name":"PreToolUse","tool_name":"Bash","tool_input":{"command":"rm -rf /tmp/demo"}}'
```

## ถอนการติดตั้ง hooks

- Windows: `.\scripts\uninstall-hooks.ps1`
- macOS/Linux: `./scripts/uninstall-hooks.sh`

ทุกสคริปต์จะสำรอง `~/.claude/settings.json` หรือ `$HOME\.claude\settings.json` ไว้ก่อน

## Troubleshooting

### API ไม่ขึ้น

- ตรวจว่า port `5057` ยังไม่ถูกใช้งาน
- ตรวจว่า `dotnet` หรือ Docker ใช้งานได้

### ได้ 401 invalid token

- ตรวจว่า header เป็น `Authorization: Bearer local-dev-token`
- ถ้าเปลี่ยน token แล้วให้ตั้ง `TRACE_HUB_TOKEN` ให้ตรงทั้ง API และ hook config

### ไม่มี event แสดงใน dashboard

- ตรวจว่า API กำลังรันอยู่
- ตรวจว่า hooks ถูกติดตั้งแล้วจาก `/hooks`
- ลองยิง sample event ด้วย `curl`

### Port ชน

- เปลี่ยน `TRACE_HUB_PORT`
- ถ้าใช้ Docker ให้เปลี่ยน port mapping ใน `docker-compose.yml`

### อยากย้อน settings เดิม

- ใช้ไฟล์ backup ที่สคริปต์สร้างไว้ในโฟลเดอร์ `.claude`

## Security notes

- อย่า expose endpoint นี้ออก internet โดยตรง
- ถ้าใช้ร่วมกันหลายคนให้เปลี่ยน token จากค่า default
- แม้ระบบจะ redact secrets แล้ว แต่ raw prompt อาจยังมีข้อมูลอ่อนได้ ควรระวังข้อมูลที่ส่งเข้า Claude Code

## หมายเหตุเรื่อง Claude Code settings schema

ตัวอย่างใน `configs/claude/settings.trace.example.json` อ้างอิงรูปแบบ HTTP hooks จากเอกสาร Claude Code official ปัจจุบัน (`type`, `url`, `headers`, `allowedHttpHookUrls`) หาก Claude Code รุ่นที่ใช้อยู่มี schema ต่างออกไปเล็กน้อย ให้ปรับ field ตามเวอร์ชันนั้น แต่ endpoint และ header ควรคงเดิม

