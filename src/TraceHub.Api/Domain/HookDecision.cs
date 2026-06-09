namespace TraceHub.Api.Domain;

public sealed record HookDecision(
    bool Allowed,
    string RiskLevel,
    string? DenyReason
)
{
    public static HookDecision Allow(string riskLevel = "low") => new(true, riskLevel, null);

    public static HookDecision Deny(string reason, string riskLevel = "high") => new(false, riskLevel, reason);
}

