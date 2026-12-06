namespace SpecTreeGitMcp.Providers;

public sealed record PrOutcome(
    bool Allowed,
    string Decision,
    bool DryRun,
    string Request,
    PrInfo? Pr,
    IReadOnlyList<PrInfo> Prs,
    IReadOnlyList<CheckInfo> Checks,
    IReadOnlyList<string> AdrFindings);