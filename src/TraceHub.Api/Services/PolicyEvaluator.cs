using System.Text.Json;
using System.Text.RegularExpressions;
using TraceHub.Api.Domain;

namespace TraceHub.Api.Services;

public sealed partial class PolicyEvaluator
{
    private const string DenyReason = "Blocked by Agent Trace policy: destructive or high-risk shell command detected.";
    private static readonly HashSet<string> ShellToolNames = new(StringComparer.OrdinalIgnoreCase)
    {
        "bash",
        "shell"
    };

    public HookDecision Evaluate(JsonElement payload)
    {
        var hookEventName = GetString(payload, "hook_event_name");
        if (!string.Equals(hookEventName, "PreToolUse", StringComparison.Ordinal))
        {
            return HookDecision.Allow("low");
        }

        var toolName = GetString(payload, "tool_name");
        if (string.IsNullOrWhiteSpace(toolName) || !ShellToolNames.Contains(toolName))
        {
            return HookDecision.Allow("low");
        }

        var command = GetNestedString(payload, "tool_input", "command");
        if (!string.IsNullOrWhiteSpace(command) && RiskyCommandRegex().IsMatch(command))
        {
            return HookDecision.Deny(DenyReason, "high");
        }

        return HookDecision.Allow("medium");
    }

    private static string? GetString(JsonElement payload, string propertyName)
        => payload.TryGetProperty(propertyName, out var value) && value.ValueKind == JsonValueKind.String
            ? value.GetString()
            : null;

    private static string? GetNestedString(JsonElement payload, string propertyName, string nestedPropertyName)
    {
        if (!payload.TryGetProperty(propertyName, out var value) || value.ValueKind != JsonValueKind.Object)
        {
            return null;
        }

        return value.TryGetProperty(nestedPropertyName, out var nestedValue) && nestedValue.ValueKind == JsonValueKind.String
            ? nestedValue.GetString()
            : null;
    }

    [GeneratedRegex(@"\b(rm\s+-rf|sudo\s+rm|git\s+push\s+--force|git\s+reset\s+--hard|kubectl\s+delete|helm\s+uninstall|terraform\s+destroy|docker\s+system\s+prune|drop\s+database|truncate\s+table)\b", RegexOptions.IgnoreCase | RegexOptions.Compiled)]
    private static partial Regex RiskyCommandRegex();
}

