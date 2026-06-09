using System.Text.RegularExpressions;

namespace TraceHub.Api.Services;

public sealed partial class Redactor
{
    private const string Redacted = "[REDACTED]";

    public string Redact(string rawJson)
    {
        if (string.IsNullOrWhiteSpace(rawJson))
        {
            return rawJson;
        }

        var redacted = rawJson;
        redacted = AuthorizationHeaderRegex().Replace(redacted, "$1" + Redacted);
        redacted = SensitiveJsonFieldRegex().Replace(redacted, m => $"{m.Groups[1].Value}{Redacted}{m.Groups[3].Value}");
        redacted = QuerySecretRegex().Replace(redacted, m => $"{m.Groups[1].Value}{Redacted}");
        redacted = EnvAssignmentRegex().Replace(redacted, m => $"{m.Groups[1].Value}{Redacted}");
        redacted = AwsAccessKeyRegex().Replace(redacted, Redacted);
        redacted = GitHubTokenRegex().Replace(redacted, Redacted);
        redacted = OpenAiKeyRegex().Replace(redacted, Redacted);
        redacted = AnthropicKeyRegex().Replace(redacted, Redacted);
        redacted = EmailRegex().Replace(redacted, "[EMAIL_REDACTED]");
        redacted = ThaiPhoneRegex().Replace(redacted, "[PHONE_REDACTED]");
        return redacted;
    }

    [GeneratedRegex("(Authorization\\s*[:=]\\s*Bearer\\s+)([^\\s\\\",}]+)", RegexOptions.IgnoreCase | RegexOptions.Compiled)]
    private static partial Regex AuthorizationHeaderRegex();

    [GeneratedRegex("(\"(?:authorization|api[_-]?key|apikey|token|password|secret|access[_-]?token|refresh[_-]?token)\"\\s*:\\s*\")([^\"]*)(\")", RegexOptions.IgnoreCase | RegexOptions.Compiled)]
    private static partial Regex SensitiveJsonFieldRegex();

    [GeneratedRegex("((?:api[_-]?key|apikey|token|password)=)([^&\\s\\\",}]+)", RegexOptions.IgnoreCase | RegexOptions.Compiled)]
    private static partial Regex QuerySecretRegex();

    [GeneratedRegex("((?:[A-Z0-9_]*(?:TOKEN|PASSWORD|SECRET|API_KEY|APIKEY))=)([^\\s\\\",}]+)", RegexOptions.IgnoreCase | RegexOptions.Compiled)]
    private static partial Regex EnvAssignmentRegex();

    [GeneratedRegex(@"\bAKIA[0-9A-Z]{16}\b", RegexOptions.Compiled)]
    private static partial Regex AwsAccessKeyRegex();

    [GeneratedRegex(@"\b(?:ghp|gho|ghu|ghs|github_pat)_[A-Za-z0-9_]{20,}\b", RegexOptions.Compiled)]
    private static partial Regex GitHubTokenRegex();

    [GeneratedRegex(@"\bsk-[A-Za-z0-9]{16,}\b", RegexOptions.Compiled)]
    private static partial Regex OpenAiKeyRegex();

    [GeneratedRegex(@"\bsk-ant-[A-Za-z0-9\-_]{16,}\b", RegexOptions.Compiled)]
    private static partial Regex AnthropicKeyRegex();

    [GeneratedRegex(@"\b[A-Z0-9._%+\-]+@[A-Z0-9.\-]+\.[A-Z]{2,}\b", RegexOptions.IgnoreCase | RegexOptions.Compiled)]
    private static partial Regex EmailRegex();

    [GeneratedRegex(@"(?<!\d)(?:\+66|0)(?:\d[\s-]?){8,9}(?!\d)", RegexOptions.Compiled)]
    private static partial Regex ThaiPhoneRegex();
}

