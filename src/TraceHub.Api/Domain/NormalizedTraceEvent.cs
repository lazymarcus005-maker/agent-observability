namespace TraceHub.Api.Domain;

public sealed record NormalizedTraceEvent(
    string Id,
    string Provider,
    string Product,
    string Source,
    string SessionId,
    string? Cwd,
    string? HookEventName,
    string? ToolName,
    string Phase,
    string EventType,
    string Status,
    string RiskLevel,
    string Summary,
    object? Payload,
    DateTimeOffset TimestampUtc
);

