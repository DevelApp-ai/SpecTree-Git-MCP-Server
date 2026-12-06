namespace SpecTreeGitMcp.Domain;

public sealed record CommandOutcome(
    bool Allowed,
    string Decision,
    bool DryRun,
    IReadOnlyList<string> Argv,
    GitResult? Result);