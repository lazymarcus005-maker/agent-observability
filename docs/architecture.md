# Agent Trace Hub Architecture

## System overview

Agent Trace Hub เป็น MVP สำหรับรับ Claude Code HTTP hook events, ทำ redaction, ประเมิน policy, บันทึกลง JSONL และแสดงผลผ่าน dashboard แบบ static ที่เสิร์ฟจาก API เดียวกัน

## System diagram

```mermaid
flowchart LR
    CC["Claude Code"] -->|HTTP hook POST| API["TraceHub API (.NET 8 Minimal API)"]
    API --> REDACT["Redactor"]
    API --> POLICY["PolicyEvaluator"]
    API --> STORE["JsonlTraceStore"]
    STORE --> FILE["data/trace-events.jsonl"]
    API --> UI["Static Dashboard"]
    Browser["Browser"] --> UI
```

## Request flow for Claude Code hook

1. Claude Code ส่ง HTTP POST มาที่ `/api/hooks/claude`
2. API ตรวจ Bearer token
3. API อ่าน raw body และทำ redaction ก่อน parse
4. API normalize payload เป็น `NormalizedTraceEvent`
5. API ประเมิน policy สำหรับ `PreToolUse`
6. API บันทึก event ที่ redacted แล้วลง JSONL
7. API ส่ง hook response กลับ Claude Code

## Policy decision flow

1. ตรวจว่า event เป็น `PreToolUse` หรือไม่
2. ตรวจว่า `tool_name` เป็น shell tool หรือไม่
3. ดึงคำสั่งจาก `tool_input.command`
4. match กับรายการคำสั่งเสี่ยง
5. ถ้าเสี่ยงให้ตอบ deny พร้อมเหตุผล

## Data flow

- Raw payload เข้าสู่ API
- Redacted payload ถูก parse เป็น JSON
- Payload ถูก normalize เป็น event กลาง
- Event ถูก append เป็น JSON object ต่อหนึ่งบรรทัดใน `data/trace-events.jsonl`
- Dashboard เรียก `/api/sessions` และ `/api/events`

## Security model

- ใช้ Bearer token สำหรับ hook endpoint
- ไม่ log ค่า Authorization header
- redact ค่าที่มีลักษณะเป็น secret ก่อน persist
- block คำสั่ง shell เสี่ยงใน `PreToolUse`
- แนะนำใช้งานกับ `localhost` เท่านั้นใน MVP

## Storage model

- ใช้ไฟล์ `data/trace-events.jsonl`
- append-only เพื่อลดความซับซ้อน
- ใช้ `SemaphoreSlim` กันการ append/read ชนกันใน process เดียว
- ถ้าไฟล์ยังไม่ถูกสร้าง API จะคืน array ว่าง

## UI model

- หน้าเดียวจาก `wwwroot/index.html`
- แสดง health, session list, timeline, payload detail
- ใช้ vanilla HTML/CSS/JS ไม่มี build step

## PreToolUse allow sequence

```mermaid
sequenceDiagram
    participant C as Claude Code
    participant A as TraceHub API
    participant R as Redactor
    participant P as PolicyEvaluator
    participant S as JsonlTraceStore

    C->>A: POST /api/hooks/claude
    A->>R: Redact raw JSON
    R-->>A: Redacted JSON
    A->>P: Evaluate PreToolUse
    P-->>A: Allow (medium)
    A->>S: Append normalized event
    S-->>A: Stored
    A-->>C: 200 {}
```

## PreToolUse deny sequence

```mermaid
sequenceDiagram
    participant C as Claude Code
    participant A as TraceHub API
    participant R as Redactor
    participant P as PolicyEvaluator
    participant S as JsonlTraceStore

    C->>A: POST /api/hooks/claude
    A->>R: Redact raw JSON
    R-->>A: Redacted JSON
    A->>P: Evaluate risky shell command
    P-->>A: Deny (high)
    A->>S: Append normalized event
    S-->>A: Stored
    A-->>C: 200 deny response
```

## Upgrade path to production

- เปลี่ยน `JsonlTraceStore` เป็น interface และเพิ่ม DB implementation
- เพิ่ม OpenTelemetry export สำหรับ observability backend
- ย้าย deny rules ไป config file
- เพิ่ม auth/RBAC สำหรับ dashboard และ APIs
- เพิ่ม retention, indexing, และ search

