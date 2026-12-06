using System.ComponentModel;
using System.Text.Json;

using ModelContextProtocol.Server;

using SpecTreeGitMcp.Domain;

namespace SpecTreeGitMcp.Mcp;

/// <summary>
/// Policy-gated write tools. Each call is decided by the PolicyEngine first,
/// supports dryRun (argv reported, nothing executed), and is audited append-only.
/// Result JSON: { allowed, decision, dryRun, repo, argv, result }.
/// </summary>
[McpServerToolType]
public sealed class GitWriteTools
{
    private static readonly JsonSerializerOptions JsonOptions = new() { PropertyNamingPolicy = JsonNamingPolicy.CamelCase };

    private readonly GitToolService _service;

    public GitWriteTools(GitToolService service)
    {
        ArgumentNullException.ThrowIfNull(service);
        _service = service;
    }

    [McpServerTool(Name = "git_add")]
    [Description("Stage paths inside a repo alias. Policy-gated and audited.")]
    public async Task<string> AddAsync(string repo, List<string> paths, bool dryRun = false, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(repo);
        return Ok(await _service.AddAsync(repo, paths, dryRun, cancellationToken).ConfigureAwait(false), repo);
    }

    [McpServerTool(Name = "git_commit")]
    [Description("Commit staged changes in a repo alias. Policy-gated and audited.")]
    public async Task<string> CommitAsync(string repo, string message, bool dryRun = false, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(repo);
        return Ok(await _service.CommitAsync(repo, message, dryRun, cancellationToken).ConfigureAwait(false), repo);
    }

    [McpServerTool(Name = "git_checkout")]
    [Description("Checkout a branch in a repo alias, optionally creating it. Policy-gated and audited.")]
    public async Task<string> CheckoutAsync(string repo, string branch, bool create = false, bool dryRun = false, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(repo);
        return Ok(await _service.CheckoutAsync(repo, branch, create, dryRun, cancellationToken).ConfigureAwait(false), repo);
    }

    [McpServerTool(Name = "git_branch_create")]
    [Description("Create a branch in a repo alias. Policy-gated and audited.")]
    public async Task<string> BranchCreateAsync(string repo, string name, bool dryRun = false, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(repo);
        return Ok(await _service.BranchCreateAsync(repo, name, dryRun, cancellationToken).ConfigureAwait(false), repo);
    }

    [McpServerTool(Name = "git_branch_delete")]
    [Description("Delete a branch in a repo alias. Policy-gated and audited.")]
    public async Task<string> BranchDeleteAsync(string repo, string name, bool dryRun = false, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(repo);
        return Ok(await _service.BranchDeleteAsync(repo, name, dryRun, cancellationToken).ConfigureAwait(false), repo);
    }

    [McpServerTool(Name = "git_push")]
    [Description("Push a branch to a remote. Denied to protected branches for gated actors. Policy-gated and audited.")]
    public async Task<string> PushAsync(string repo, string? remote = null, string? branch = null, bool setUpstream = false, bool dryRun = false, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(repo);
        return Ok(await _service.PushAsync(repo, remote, branch, setUpstream, dryRun, cancellationToken).ConfigureAwait(false), repo);
    }

    [McpServerTool(Name = "git_pull")]
    [Description("Pull from a remote in a repo alias. Policy-gated and audited.")]
    public async Task<string> PullAsync(string repo, string? remote = null, string? branch = null, bool dryRun = false, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(repo);
        return Ok(await _service.PullAsync(repo, remote, branch, dryRun, cancellationToken).ConfigureAwait(false), repo);
    }

    [McpServerTool(Name = "git_merge")]
    [Description("Merge a branch into the current branch of a repo alias. Policy-gated and audited.")]
    public async Task<string> MergeAsync(string repo, string branch, bool dryRun = false, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(repo);
        return Ok(await _service.MergeAsync(repo, branch, dryRun, cancellationToken).ConfigureAwait(false), repo);
    }

    [McpServerTool(Name = "git_stash")]
    [Description("Stash working-tree changes in a repo alias. Policy-gated and audited.")]
    public async Task<string> StashAsync(string repo, bool includeUntracked = false, string? message = null, bool dryRun = false, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(repo);
        return Ok(await _service.StashAsync(repo, includeUntracked, message, dryRun, cancellationToken).ConfigureAwait(false), repo);
    }

    private static string Ok(CommandOutcome outcome, string repo)
    {
        var payload = new
        {
            allowed = outcome.Allowed,
            decision = outcome.Decision,
            dryRun = outcome.DryRun,
            repo,
            argv = outcome.Argv,
            result = outcome.Result is { } r
                ? (object)new { success = r.Success, exitCode = r.ExitCode, stdout = r.StdOut, stderr = r.StdErr, durationMs = r.DurationMs }
                : null
        };
        return JsonSerializer.Serialize(payload, JsonOptions);
    }
}