using System.ComponentModel;
using System.Diagnostics.CodeAnalysis;
using System.Text.Json;

using ModelContextProtocol.Server;

namespace SpecTreeGitMcp.Mcp;

/// <summary>
/// Orchestration tool: spectree_onboard_pr runs the SpecTree onboarding for a repo
/// alias and delivers the result as a PR for human review (ADR-0009). dryRun plans
/// every step (git argv + REST request) without executing anything. Result is JSON.
/// </summary>
[McpServerToolType]
[SuppressMessage("Performance", "CA1822:Mark members as static", Justification = "MCP SDK invokes tool methods on a DI-created instance")]
public sealed class OnboardPrTools
{
    private static readonly JsonSerializerOptions JsonOptions = new() { PropertyNamingPolicy = JsonNamingPolicy.CamelCase };

    private readonly OnboardPrService _service;

    public OnboardPrTools(OnboardPrService service)
    {
        ArgumentNullException.ThrowIfNull(service);
        _service = service;
    }

    [McpServerTool(Name = "spectree_onboard_pr")]
    [Description("Run spectree_onboard for a repo alias and deliver the result as a PR: feature branch, Title (#N) commit, push, github_pr_create with ADR-#### citation in the body. Every step is policy-gated and audited. dryRun plans all steps without executing.")]
    public async Task<string> OnboardPrAsync(string repo, int issueNumber, string baseBranch = "main", bool dryRun = false, string? outputDir = null, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(repo);
        var o = await _service.RunAsync(repo, issueNumber, baseBranch, dryRun, outputDir, cancellationToken).ConfigureAwait(false);
        return JsonSerializer.Serialize(
            new
            {
                completed = o.Completed,
                repo = o.Repo,
                branch = o.Branch,
                title = o.Title,
                dryRun = o.DryRun,
                outputFileCount = o.OutputFileCount,
                converged = o.Converged,
                steps = o.Steps.Select(s => new { command = s.Command, allowed = s.Allowed, decision = s.Decision, dryRun = s.DryRun, argv = s.Argv, success = s.Success, error = s.Error }),
                pr = o.Pr is null ? null : new { allowed = o.Pr.Allowed, decision = o.Pr.Decision, dryRun = o.Pr.DryRun, request = o.Pr.Request, number = o.Pr.Pr is null ? (int?)null : o.Pr.Pr.Number, state = o.Pr.Pr is null ? null : o.Pr.Pr.State, url = o.Pr.Pr is null ? null : o.Pr.Pr.Url, adrFindings = o.Pr.AdrFindings }
            },
            JsonOptions);
    }
}