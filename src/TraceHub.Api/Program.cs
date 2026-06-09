using System.Text.Json;
using Microsoft.AspNetCore.Http.Json;
using TraceHub.Api.Domain;
using TraceHub.Api.Services;

var builder = WebApplication.CreateBuilder(args);

var port = builder.Configuration["TRACE_HUB_PORT"] ?? Environment.GetEnvironmentVariable("TRACE_HUB_PORT") ?? "5057";
builder.WebHost.UseUrls($"http://0.0.0.0:{port}");

builder.Services.Configure<JsonOptions>(options =>
{
    options.SerializerOptions.PropertyNamingPolicy = JsonNamingPolicy.CamelCase;
    options.SerializerOptions.WriteIndented = false;
});
builder.Services.AddSingleton<JsonlTraceStore>();
builder.Services.AddSingleton<Redactor>();
builder.Services.AddSingleton<PolicyEvaluator>();

var app = builder.Build();
app.UseDefaultFiles();
app.UseStaticFiles();

var logger = app.Logger;
var traceHubToken = builder.Configuration["TRACE_HUB_TOKEN"] ?? Environment.GetEnvironmentVariable("TRACE_HUB_TOKEN") ?? "local-dev-token";

app.MapGet("/health", () => Results.Ok(new
{
    status = "ok",
    service = "TraceHub.Api",
    timestampUtc = DateTimeOffset.UtcNow
}));

app.MapPost("/api/hooks/claude", async (HttpRequest request, JsonlTraceStore store, Redactor redactor, PolicyEvaluator policyEvaluator, CancellationToken cancellationToken) =>
{
    if (!IsAuthorized(request, traceHubToken))
    {
        logger.LogWarning("invalid token");
        return Results.Unauthorized();
    }

    if (request.ContentLength is > 1_048_576)
    {
        return Results.BadRequest(new { error = "Payload too large." });
    }

    string rawBody;
    using (var reader = new StreamReader(request.Body))
    {
        rawBody = await reader.ReadToEndAsync(cancellationToken);
    }

    if (string.IsNullOrWhiteSpace(rawBody))
    {
        return Results.BadRequest(new { error = "Request body is required." });
    }

    var redactedBody = redactor.Redact(rawBody);

    JsonDocument document;
    try
    {
        document = JsonDocument.Parse(redactedBody);
    }
    catch (JsonException)
    {
        return Results.BadRequest(new { error = "Invalid JSON payload." });
    }

    using (document)
    {
        var payload = document.RootElement.Clone();
        var hookEventName = GetString(payload, "hook_event_name");
        var toolName = GetString(payload, "tool_name");

        logger.LogInformation("event received: {HookEventName}", hookEventName ?? "unknown");

        var decision = policyEvaluator.Evaluate(payload);
        var normalizedEvent = Normalize(payload, decision);

        try
        {
            await store.AppendAsync(normalizedEvent, cancellationToken);
            logger.LogInformation("event stored: {EventId}", normalizedEvent.Id);
        }
        catch (Exception)
        {
            return Results.Json(new { error = "Failed to persist trace event." }, statusCode: StatusCodes.Status500InternalServerError);
        }

        if (!decision.Allowed && string.Equals(hookEventName, "PreToolUse", StringComparison.Ordinal))
        {
            logger.LogWarning("policy denied: {ToolName}", toolName ?? "unknown");
            return Results.Ok(new
            {
                hookSpecificOutput = new
                {
                    hookEventName = "PreToolUse",
                    permissionDecision = "deny",
                    permissionDecisionReason = decision.DenyReason
                }
            });
        }

        return Results.Ok(new { });
    }
});

app.MapGet("/api/sessions", async (int? limit, JsonlTraceStore store, CancellationToken cancellationToken) =>
{
    try
    {
        return Results.Ok(await store.ReadLatestSessionsAsync(NormalizeLimit(limit, 50, 500), cancellationToken));
    }
    catch (Exception)
    {
        return Results.Json(new { error = "Failed to read sessions." }, statusCode: StatusCodes.Status500InternalServerError);
    }
});

app.MapGet("/api/events", async (string? sessionId, int? limit, JsonlTraceStore store, CancellationToken cancellationToken) =>
{
    try
    {
        return Results.Ok(await store.ReadLatestEventsAsync(sessionId, NormalizeLimit(limit, 200, 1000), cancellationToken));
    }
    catch (Exception)
    {
        return Results.Json(new { error = "Failed to read events." }, statusCode: StatusCodes.Status500InternalServerError);
    }
});

app.Run();

static bool IsAuthorized(HttpRequest request, string expectedToken)
{
    if (!request.Headers.TryGetValue("Authorization", out var authorizationHeader))
    {
        return false;
    }

    var header = authorizationHeader.ToString();
    if (!header.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase))
    {
        return false;
    }

    var token = header["Bearer ".Length..].Trim();
    return string.Equals(token, expectedToken, StringComparison.Ordinal);
}

static int NormalizeLimit(int? requested, int defaultValue, int maxValue)
{
    if (requested is null or <= 0)
    {
        return defaultValue;
    }

    return Math.Min(requested.Value, maxValue);
}

static string? GetString(JsonElement payload, string propertyName)
    => payload.TryGetProperty(propertyName, out var value) && value.ValueKind == JsonValueKind.String
        ? value.GetString()
        : null;

static NormalizedTraceEvent Normalize(JsonElement payload, HookDecision decision)
{
    var timestampUtc = DateTimeOffset.UtcNow;
    var hookEventName = GetString(payload, "hook_event_name");
    var toolName = GetString(payload, "tool_name");
    var sessionId = GetString(payload, "session_id");
    var cwd = GetString(payload, "cwd");
    var (phase, eventType, status) = MapHookEvent(hookEventName);
    var summary = BuildSummary(hookEventName, toolName, decision, payload);
    var payloadObject = JsonSerializer.Deserialize<object?>(payload.GetRawText());

    return new NormalizedTraceEvent(
        $"evt_{Guid.NewGuid():N}",
        "anthropic",
        "claude-code",
        "claude-code-http-hook",
        string.IsNullOrWhiteSpace(sessionId) ? "unknown-session" : sessionId,
        cwd,
        hookEventName,
        toolName,
        phase,
        eventType,
        status,
        decision.RiskLevel,
        summary,
        payloadObject,
        timestampUtc);
}

static (string Phase, string EventType, string Status) MapHookEvent(string? hookEventName) =>
    hookEventName switch
    {
        "SessionStart" => ("session", "session.started", "succeeded"),
        "UserPromptSubmit" => ("plan", "user.prompt.submitted", "succeeded"),
        "PreToolUse" => ("act", "tool.use.requested", "requested"),
        "PermissionRequest" => ("approve", "permission.requested", "requested"),
        "PostToolUse" => ("act", "tool.use.succeeded", "succeeded"),
        "PostToolUseFailure" => ("act", "tool.use.failed", "failed"),
        "Stop" => ("finalize", "turn.completed", "succeeded"),
        "StopFailure" => ("finalize", "turn.failed", "failed"),
        "PreCompact" => ("context", "context.compaction.requested", "requested"),
        "PostCompact" => ("context", "context.compaction.completed", "succeeded"),
        _ => ("unknown", "hook.event", "observed")
    };

static string BuildSummary(string? hookEventName, string? toolName, HookDecision decision, JsonElement payload)
{
    if (!decision.Allowed && !string.IsNullOrWhiteSpace(decision.DenyReason))
    {
        return decision.DenyReason;
    }

    if (string.Equals(hookEventName, "PreToolUse", StringComparison.Ordinal) && !string.IsNullOrWhiteSpace(toolName))
    {
        var command = payload.TryGetProperty("tool_input", out var toolInput) &&
                      toolInput.ValueKind == JsonValueKind.Object &&
                      toolInput.TryGetProperty("command", out var commandValue) &&
                      commandValue.ValueKind == JsonValueKind.String
            ? commandValue.GetString()
            : null;

        return string.IsNullOrWhiteSpace(command)
            ? $"Tool request observed for {toolName}."
            : $"Tool request observed for {toolName}: {command}.";
    }

    return string.IsNullOrWhiteSpace(hookEventName)
        ? "Observed Claude Code hook event."
        : $"Observed Claude Code hook event: {hookEventName}.";
}
