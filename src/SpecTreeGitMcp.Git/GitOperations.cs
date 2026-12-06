using SpecTreeGitMcp.Domain;

namespace SpecTreeGitMcp.Git;

public sealed class GitOperations
{
    private readonly GitProcess _process;
    private readonly RepoScope _scope;

    public GitOperations(GitProcess process, RepoScope scope)
    {
        ArgumentNullException.ThrowIfNull(process);
        ArgumentNullException.ThrowIfNull(scope);
        _process = process;
        _scope = scope;
    }

    public Task<GitResult> StatusAsync(string repo, bool porcelain, CancellationToken cancellationToken = default)
    {
        var args = porcelain ? new[] { "status", "--porcelain" } : new[] { "status" };
        return RunCheckedAsync(repo, args, cancellationToken);
    }

    public Task<GitResult> DiffAsync(string repo, string? path, bool staged, string? reference, CancellationToken cancellationToken = default)
    {
        var root = ResolveOrThrow(repo);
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
            args.Add(_scope.EnsureInsideRoot(root, path));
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
        var root = ResolveOrThrow(repo);
        var args = new List<string> { "show", revision };
        if (path is not null)
        {
            args.Add("--");
            args.Add(_scope.EnsureInsideRoot(root, path));
        }

        return _process.RunAsync(root, args, cancellationToken);
    }

    public Task<GitResult> BranchListAsync(string repo, bool all, CancellationToken cancellationToken = default)
    {
        var args = all ? new[] { "branch", "--all" } : new[] { "branch" };
        return RunCheckedAsync(repo, args, cancellationToken);
    }

    public Task<GitResult> RemoteListAsync(string repo, CancellationToken cancellationToken = default) =>
        RunCheckedAsync(repo, new[] { "remote" }, cancellationToken);

    private Task<GitResult> RunCheckedAsync(string repo, IReadOnlyList<string> args, CancellationToken cancellationToken) =>
        _process.RunAsync(ResolveOrThrow(repo), args, cancellationToken);

    private string ResolveOrThrow(string repo) =>
        _scope.ResolveRepo(repo) ?? throw new InvalidOperationException($"repo '{repo}' is not a configured repo root");
}