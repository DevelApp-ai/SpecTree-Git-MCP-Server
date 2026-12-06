namespace SpecTreeGitMcp.Domain;

public sealed record GitResult(bool Success, int ExitCode, string StdOut, string StdErr, long DurationMs);