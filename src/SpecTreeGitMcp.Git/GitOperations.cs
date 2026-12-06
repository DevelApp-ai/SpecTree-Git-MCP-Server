using SpecTreeGitMcp.Domain;

namespace SpecTreeGitMcp.Git;

public sealed class GitOperations
{
    private static readonly string[] StatusPorcelainArgs = ["status", "--porcelain"];
    private static readonly string[] StatusArgs = ["status"];
    private static readonly string[] BranchAllArgs = ["branch", "--all"];
    private static readonly string[] BranchArgs = ["branch"];
    private static readonly string[] RemoteArgs = ["remote"];

    private readonly GitProcess _process;
    private readonly RepoScope _scope;

    public GitOperations(GitProcess process, RepoScope scope)
    {
        ArgumentNullException.ThrowIfNull(process);
        ArgumentNullException.ThrowIfNull(scope);
        _process = process;
        _scope = scope;
    }

    public Task<GitResult> StatusAsync(string repo, bool porcelain, CancellationToken cancellationToken = default) =>
        RunCheckedAsync(repo, porcelain ? StatusPorcelainArgs : StatusArgs, cancellationToken);

    public Task<GitResult> DiffAsync(string repo, string? path, bool staged, string? reference, CancellationToken cancellationToken = default)
    {
        var root = ResolveRepoOrThrow(repo);
        var args = new List<string> { "diff" };
        if (staged)
        {
            args.Add("--staged");
        }

        if (reference is not null)
        {
            args.Add(reference);
        }

        if (path is not null)
        {
            args.Add("--");
            args.Add(RepoScope.EnsureInsideRoot(root, path));
        }

        return _process.RunAsync(root, args, cancellationToken);
    }

    public Task<GitResult> LogAsync(string repo, int count, bool oneline, CancellationToken cancellationToken = default)
    {
        var args = new List<string> { "log", "-n", count.ToString(System.Globalization.CultureInfo.InvariantCulture) };
        if (oneline)
        {
            args.Add("--oneline");
        }

        return RunCheckedAsync(repo, args, cancellationToken);
    }

    public Task<GitResult> ShowAsync(string repo, string revision, string? path, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(revision);
        var root = ResolveRepoOrThrow(repo);
        var args = new List<string> { "show", revision };
        if (path is not null)
        {
            args.Add("--");
            args.Add(RepoScope.EnsureInsideRoot(root, path));
        }

        return _process.RunAsync(root, args, cancellationToken);
    }

    public Task<GitResult> BranchListAsync(string repo, bool all, CancellationToken cancellationToken = default) =>
        RunCheckedAsync(repo, all ? BranchAllArgs : BranchArgs, cancellationToken);

    public Task<GitResult> RemoteListAsync(string repo, CancellationToken cancellationToken = default) =>
        RunCheckedAsync(repo, RemoteArgs, cancellationToken);

    /// <summary>Runs an arbitrary allowlisted git subcommand inside a configured repo root.</summary>
    public Task<GitResult> RunRawAsync(string repo, IReadOnlyList<string> args, CancellationToken cancellationToken = default) =>
        _process.RunAsync(ResolveRepoOrThrow(repo), args, cancellationToken);

    public string ResolveRepoOrThrow(string repo) =>
        _scope.ResolveRepo(repo) ?? throw new InvalidOperationException($"repo '{repo}' is not a configured repo root");

    private Task<GitResult> RunCheckedAsync(string repo, IReadOnlyList<string> args, CancellationToken cancellationToken) =>
        _process.RunAsync(ResolveRepoOrThrow(repo), args, cancellationToken);
}