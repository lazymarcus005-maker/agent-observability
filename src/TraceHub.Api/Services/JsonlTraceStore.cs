using System.Text.Json;
using TraceHub.Api.Domain;

namespace TraceHub.Api.Services;

public sealed class JsonlTraceStore
{
    private readonly SemaphoreSlim _gate = new(1, 1);
    private readonly JsonSerializerOptions _serializerOptions;
    private readonly string _filePath;

    public JsonlTraceStore(IHostEnvironment environment)
    {
        _serializerOptions = new JsonSerializerOptions(JsonSerializerDefaults.Web);
        var contentRoot = new DirectoryInfo(environment.ContentRootPath);
        var repoRoot = contentRoot.Name.Equals("TraceHub.Api", StringComparison.OrdinalIgnoreCase) &&
                       contentRoot.Parent?.Name.Equals("src", StringComparison.OrdinalIgnoreCase) == true &&
                       contentRoot.Parent.Parent is not null
            ? contentRoot.Parent.Parent.FullName
            : environment.ContentRootPath;
        var dataDirectory = Path.Combine(repoRoot, "data");
        Directory.CreateDirectory(dataDirectory);
        _filePath = Path.Combine(dataDirectory, "trace-events.jsonl");
    }

    public async Task AppendAsync(NormalizedTraceEvent traceEvent, CancellationToken cancellationToken = default)
    {
        var line = JsonSerializer.Serialize(traceEvent, _serializerOptions);
        await _gate.WaitAsync(cancellationToken);
        try
        {
            await File.AppendAllTextAsync(_filePath, line + Environment.NewLine, cancellationToken);
        }
        finally
        {
            _gate.Release();
        }
    }

    public async Task<IReadOnlyList<NormalizedTraceEvent>> ReadLatestEventsAsync(string? sessionId, int limit, CancellationToken cancellationToken = default)
    {
        var events = await ReadAllEventsAsync(cancellationToken);
        IEnumerable<NormalizedTraceEvent> filtered = events;
        if (!string.IsNullOrWhiteSpace(sessionId))
        {
            filtered = filtered.Where(e => string.Equals(e.SessionId, sessionId, StringComparison.Ordinal));
        }

        return filtered
            .OrderByDescending(e => e.TimestampUtc)
            .Take(limit)
            .OrderBy(e => e.TimestampUtc)
            .ToArray();
    }

    public async Task<IReadOnlyList<SessionSummary>> ReadLatestSessionsAsync(int limit, CancellationToken cancellationToken = default)
    {
        var events = await ReadAllEventsAsync(cancellationToken);
        return events
            .GroupBy(e => e.SessionId)
            .Select(group =>
            {
                var ordered = group.OrderBy(e => e.TimestampUtc).ToArray();
                var last = ordered[^1];
                return new SessionSummary(
                    group.Key,
                    ordered.First().Cwd,
                    ordered.First().TimestampUtc,
                    last.TimestampUtc,
                    ordered.Length,
                    last.EventType,
                    group.Any(e => string.Equals(e.RiskLevel, "high", StringComparison.OrdinalIgnoreCase))
                        ? "high"
                        : group.Any(e => string.Equals(e.RiskLevel, "medium", StringComparison.OrdinalIgnoreCase))
                            ? "medium"
                            : "low");
            })
            .OrderByDescending(s => s.LastSeenUtc)
            .Take(limit)
            .ToArray();
    }

    private async Task<IReadOnlyList<NormalizedTraceEvent>> ReadAllEventsAsync(CancellationToken cancellationToken)
    {
        if (!File.Exists(_filePath))
        {
            return Array.Empty<NormalizedTraceEvent>();
        }

        var results = new List<NormalizedTraceEvent>();
        await _gate.WaitAsync(cancellationToken);
        try
        {
            await using var stream = File.Open(_filePath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
            using var reader = new StreamReader(stream);
            while (!reader.EndOfStream)
            {
                cancellationToken.ThrowIfCancellationRequested();
                var line = await reader.ReadLineAsync(cancellationToken);
                if (string.IsNullOrWhiteSpace(line))
                {
                    continue;
                }

                try
                {
                    var traceEvent = JsonSerializer.Deserialize<NormalizedTraceEvent>(line, _serializerOptions);
                    if (traceEvent is not null)
                    {
                        results.Add(traceEvent);
                    }
                }
                catch (JsonException)
                {
                }
            }
        }
        finally
        {
            _gate.Release();
        }

        return results;
    }
}

public sealed record SessionSummary(
    string SessionId,
    string? Cwd,
    DateTimeOffset FirstSeenUtc,
    DateTimeOffset LastSeenUtc,
    int EventCount,
    string LastEventType,
    string RiskLevel
);
