using System.Security.Cryptography;
using System.Text;

using SpecTreeGitMcp.Audit;
using SpecTreeGitMcp.Domain;
using SpecTreeGitMcp.Git;
using SpecTreeGitMcp.Policy;

namespace SpecTreeGitMcp.Mcp;

/// <summary>
/// Policy-gated git tool surface: every write op is decided by the PolicyEngine,
/// supports dry-run (argv reported, nothing executed), and is audited append-only.
/// </summary>
public sealed class GitToolService
{
    private readonly GitOperations _git;
    private readonly PolicyEngine _policy;
    private readonly AuditLog _audit;
    private readonly string _actor;

    public GitToolService(GitOperations git, PolicyEngine policy, AuditLog audit, string actor)
    {
        ArgumentNullException.ThrowIfNull(git);
        ArgumentNullException.ThrowIfNull(policy);
        ArgumentNullException.ThrowIfNull(audit);
        ArgumentException.ThrowIfNullOrWhiteSpace(actor);
        _git = git;
        _policy = policy;
        _audit = audit;
        _actor = actor;
    }

    public Task<CommandOutcome> AddAsync(string repo, IReadOnlyList<string> paths, bool dryRun, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(paths);
        var root = _git.ResolveRepoOrThrow(repo);
        var argv = new List<string> { "add", "--" };
        foreach (var path in paths)
        {
            argv.Add(RepoScope.EnsureInsideRoot(root, path));
        }

        var policyArgs = new Dictionary<string, object?>(StringComparer.Ordinal) { ["paths"] = paths };
        return ExecuteAsync("add", repo, policyArgs, argv, dryRun, cancellationToken);
    }

    public Task<CommandOutcome> CommitAsync(string repo, string message, bool dryRun, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(message);
        var policyArgs = new Dictionary<string, object?>(StringComparer.Ordinal) { ["message"] = message };
        return ExecuteAsync("commit", repo, policyArgs, new[] { "commit", "-m", message }, dryRun, cancellationToken);
    }

    public Task<CommandOutcome> CheckoutAsync(string repo, string branch, bool create, bool dryRun, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(branch);
        var policyArgs = new Dictionary<string, object?>(StringComparer.Ordinal) { ["branch"] = branch };
        var argv = create ? new[] { "checkout", "-b", branch } : new[] { "checkout", branch };
        return ExecuteAsync("checkout", repo, policyArgs, argv, dryRun, cancellationToken);
    }

    public Task<CommandOutcome> BranchCreateAsync(string repo, string name, bool dryRun, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        var policyArgs = new Dictionary<string, object?>(StringComparer.Ordinal) { ["branch"] = name };
        return ExecuteAsync("branch_create", repo, policyArgs, new[] { "branch", name }, dryRun, cancellationToken);
    }

    public Task<CommandOutcome> BranchDeleteAsync(string repo, string name, bool dryRun, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        var policyArgs = new Dictionary<string, object?>(StringComparer.Ordinal) { ["branch"] = name };
        return ExecuteAsync("branch_delete", repo, policyArgs, new[] { "branch", "-d", name }, dryRun, cancellationToken);
    }

    public Task<CommandOutcome> PushAsync(string repo, string? remote, string? branch, bool setUpstream, bool dryRun, CancellationToken cancellationToken = default)
    {
        var policyArgs = new Dictionary<string, object?>(StringComparer.Ordinal) { ["branch"] = branch ?? string.Empty };
        var argv = new List<string> { "push" };
        if (setUpstream)
        {
            argv.Add("--set-upstream");
            argv.Add(remote ?? "origin");
            argv.Add(branch ?? throw new ArgumentException("branch is required with setUpstream", nameof(branch)));
        }
        else
        {
            if (remote is not null)
            {
                argv.Add(remote);
            }

            if (branch is not null)
            {
                argv.Add(branch);
            }
        }

        return ExecuteAsync("push", repo, policyArgs, argv, dryRun, cancellationToken);
    }

    public Task<CommandOutcome> PullAsync(string repo, string? remote, string? branch, bool dryRun, CancellationToken cancellationToken = default)
    {
        var argv = new List<string> { "pull" };
        if (remote is not null)
        {
            argv.Add(remote);
        }

        if (branch is not null)
        {
            argv.Add(branch);
        }

        return ExecuteAsync("pull", repo, EmptyArgs, argv, dryRun, cancellationToken);
    }

    public Task<CommandOutcome> MergeAsync(string repo, string branch, bool dryRun, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(branch);
        var policyArgs = new Dictionary<string, object?>(StringComparer.Ordinal) { ["branch"] = branch };
        return ExecuteAsync("merge", repo, policyArgs, new[] { "merge", branch }, dryRun, cancellationToken);
    }

    public Task<CommandOutcome> StashAsync(string repo, bool includeUntracked, string? message, bool dryRun, CancellationToken cancellationToken = default)
    {
        var argv = new List<string> { "stash", "push" };
        if (includeUntracked)
        {
            argv.Add("-u");
        }

        if (message is not null)
        {
            argv.Add("-m");
            argv.Add(message);
        }

        return ExecuteAsync("stash", repo, EmptyArgs, argv, dryRun, cancellationToken);
    }

    private static readonly IReadOnlyDictionary<string, object?> EmptyArgs =
        new Dictionary<string, object?>(StringComparer.Ordinal);

    private async Task<CommandOutcome> ExecuteAsync(
        string command,
        string repo,
        IReadOnlyDictionary<string, object?> policyArgs,
        IReadOnlyList<string> argv,
        bool dryRun,
        CancellationToken cancellationToken)
    {
        var decision = _policy.Decide(_actor, command, policyArgs);
        GitResult? result = null;
        if (decision.Allow && !dryRun)
        {
            result = await _git.RunRawAsync(repo, argv, cancellationToken).ConfigureAwait(false);
        }

        var outcome = new CommandOutcome(decision.Allow, decision.Allow ? "allowed" : decision.Rule, dryRun, argv, result);
        _audit.Append(new AuditEntry(
            DateTimeOffset.UtcNow,
            _actor,
            command,
            repo,
            command,
            ArgHash(argv),
            outcome.Decision,
            result?.ExitCode,
            result?.DurationMs ?? 0));
        return outcome;
    }

    private static string ArgHash(IReadOnlyList<string> argv)
    {
        var bytes = SHA256.HashData(Encoding.UTF8.GetBytes(string.Join("\n", argv)));
        return Convert.ToHexString(bytes)[..16];
    }
}