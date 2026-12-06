namespace SpecTreeGitMcp.Domain;

public sealed record PolicyDecision(bool Allow, string Reason, string Rule);