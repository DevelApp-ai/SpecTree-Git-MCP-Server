using System.ComponentModel;
using System.Text.Json;

using ModelContextProtocol.Server;

using SpecTreeGitMcp.Domain;
using SpecTreeGitMcp.Git;

namespace SpecTreeGitMcp.Mcp;

/// <summary>
/// Read-only git tools. Every result is a JSON document in content[0].text:
/// { ok, repo, exitCode, stdout, stderr, durationMs }.
/// </summary>
[McpServerToolType]
public sealed class GitReadTools
{
    private static readonly JsonSerializerOptions JsonOptions = new() { PropertyNamingPolicy = JsonNamingPolicy.CamelCase };

    private readonly GitOperations _git;

    public GitReadTools(GitOperations git)
    {
        ArgumentNullException.ThrowIfNull(git);
        _git = git;
    }

    [McpServerTool(Name = "git_status")]
    [Description("git status of a repo alias. Read-only.")]
    public async Task<string> StatusAsync(string repo, bool porcelain = false, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(repo);
        return Ok(await _git.StatusAsync(repo, porcelain, cancellationToken).ConfigureAwait(false), repo);
    }

    [McpServerTool(Name = "git_log")]
    [Description("git log of a repo alias. Read-only.")]
    public async Task<string> LogAsync(string repo, int count = 20, bool oneline = true, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(repo);
        return Ok(await _git.LogAsync(repo, count, oneline, cancellationToken).ConfigureAwait(false), repo);
    }

    [McpServerTool(Name = "git_diff")]
    [Description("git diff of a repo alias, optionally staged, limited to a path or against a reference. Read-only.")]
    public async Task<string> DiffAsync(string repo, string? path = null, bool staged = false, string? reference = null, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(repo);
        return Ok(await _git.DiffAsync(repo, path, staged, reference, cancellationToken).ConfigureAwait(false), repo);
    }

    [McpServerTool(Name = "git_show")]
    [Description("git show of a revision in a repo alias, optionally limited to a path. Read-only.")]
    public async Task<string> ShowAsync(string repo, string revision, string? path = null, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(repo);
        ArgumentException.ThrowIfNullOrWhiteSpace(revision);
        return Ok(await _git.ShowAsync(repo, revision, path, cancellationToken).ConfigureAwait(false), repo);
    }

    [McpServerTool(Name = "git_branch_list")]
    [Description("List branches of a repo alias. Read-only.")]
    public async Task<string> BranchListAsync(string repo, bool all = false, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(repo);
        return Ok(await _git.BranchListAsync(repo, all, cancellationToken).ConfigureAwait(false), repo);
    }

    [McpServerTool(Name = "git_remote_list")]
    [Description("List remotes of a repo alias. Read-only.")]
    public async Task<string> RemoteListAsync(string repo, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(repo);
        return Ok(await _git.RemoteListAsync(repo, cancellationToken).ConfigureAwait(false), repo);
    }

    private static string Ok(GitResult result, string repo) =>
        JsonSerializer.Serialize(
            new { ok = result.Success, repo, exitCode = result.ExitCode, stdout = result.StdOut, stderr = result.StdErr, durationMs = result.DurationMs },
            JsonOptions);
}