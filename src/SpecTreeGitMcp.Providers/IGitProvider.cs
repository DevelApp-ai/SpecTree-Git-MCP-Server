namespace SpecTreeGitMcp.Providers;

public sealed record PrInfo(int Number, string Title, string State, string Url, string HeadBranch, string BaseBranch);

public sealed record CheckInfo(string Name, string Status, string? Conclusion, string Url);

/// <summary>
/// Provider boundary (ADR-0006/ADR-0008): today only GitHub over REST;
/// the approval gate is the PR itself - agents never land on protected branches.
/// </summary>
public interface IGitProvider
{
    string Kind { get; }

    Task<PrInfo> CreatePullRequestAsync(string repo, string headBranch, string baseBranch, string title, string body, bool dryRun, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<PrInfo>> ListPullRequestsAsync(string repo, string state, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<CheckInfo>> GetPullRequestChecksAsync(string repo, int prNumber, CancellationToken cancellationToken = default);
}