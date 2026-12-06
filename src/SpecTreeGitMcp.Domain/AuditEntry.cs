namespace SpecTreeGitMcp.Domain;

public sealed record AuditEntry(
    DateTimeOffset Ts,
    string Actor,
    string Tool,
    string Repo,
    string Command,
    string ArgHash,
    string Decision,
    int? ExitCode,
    long DurationMs);