using System.ComponentModel;
using System.Text.Json;

using ModelContextProtocol.Server;

using SpecTreeGitMcp.Providers;

namespace SpecTreeGitMcp.Mcp;

/// <summary>
/// Provider tools: the approval-gate surface. github_pr_create opens the PR a human
/// reviews; github_pr_list/github_pr_checks read PR state and CI. JSON results.
/// </summary>
[McpServerToolType]
public sealed class ProviderTools
{
    private static readonly JsonSerializerOptions JsonOptions = new() { PropertyNamingPolicy = JsonNamingPolicy.CamelCase };

    private readonly ProviderToolService _service;

    public ProviderTools(ProviderToolService service)
    {
        ArgumentNullException.ThrowIfNull(service);
        _service = service;
    }

    [McpServerTool(Name = "github_pr_create")]
    [Description("Open a PR from a feature branch to the base branch (default main). Policy-gated: Title (#N) title, ADR-#### citation in the body, protected branches cannot be the head. dryRun reports the request without calling GitHub.")]
    public async Task<string> CreatePrAsync(string repo, string head, string title, string body, string baseBranch = "main", bool dryRun = false, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(repo);
        var o = await _service.CreatePrAsync(repo, head, title, body ?? string.Empty, string.IsNullOrWhiteSpace(baseBranch) ? "main" : baseBranch, dryRun, cancellationToken).ConfigureAwait(false);
        return Json(o);
    }

    [McpServerTool(Name = "github_pr_list")]
    [Description("List PRs of a repo alias by state (open/closed/all). Read-only.")]
    public async Task<string> ListPrAsync(string repo, string state = "open", bool dryRun = false, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(repo);
        var o = await _service.ListPrAsync(repo, string.IsNullOrWhiteSpace(state) ? "open" : state, dryRun, cancellationToken).ConfigureAwait(false);
        return Json(o);
    }

    [McpServerTool(Name = "github_pr_checks")]
    [Description("List check runs of a PR (CI gate status). Read-only.")]
    public async Task<string> ChecksAsync(string repo, int prNumber, bool dryRun = false, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(repo);
        var o = await _service.ChecksAsync(repo, prNumber, dryRun, cancellationToken).ConfigureAwait(false);
        return Json(o);
    }

    private static string Json(PrOutcome o) => JsonSerializer.Serialize(
        new
        {
            allowed = o.Allowed,
            decision = o.Decision,
            dryRun = o.DryRun,
            request = o.Request,
            pr = o.Pr is null ? null : new { number = o.Pr.Number, title = o.Pr.Title, state = o.Pr.State, url = o.Pr.Url, head = o.Pr.HeadBranch, @base = o.Pr.BaseBranch },
            prs = o.Prs.Select(p => new { number = p.Number, title = p.Title, state = p.State, url = p.Url, head = p.HeadBranch, @base = p.BaseBranch }),
            checks = o.Checks.Select(c => new { name = c.Name, status = c.Status, conclusion = c.Conclusion, url = c.Url }),
            adrFindings = o.AdrFindings
        },
        JsonOptions);
}