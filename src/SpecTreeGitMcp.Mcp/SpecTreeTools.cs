using System.ComponentModel;
using System.Diagnostics.CodeAnalysis;
using System.Text.Json;

using ModelContextProtocol.Server;

using SpecTreeGitMcp.Git;
using SpecTreeGitMcp.SpecTree;

namespace SpecTreeGitMcp.Mcp;

/// <summary>
/// SpecTree onboarding/guardrail tools backed by the pinned SpecTreeGenerator
/// (external/SpecTreeGenerator). spectree_onboard targets &lt;repo&gt;/.spectree by
/// default; check/status are read-only guardrail runs. Results are JSON.
/// </summary>
[McpServerToolType]
[SuppressMessage("Performance", "CA1822:Mark members as static", Justification = "MCP SDK invokes tool methods on a DI-created instance")]
public sealed class SpecTreeTools
{
    private static readonly JsonSerializerOptions JsonOptions = new() { PropertyNamingPolicy = JsonNamingPolicy.CamelCase };

    private readonly GitOperations _git;

    public SpecTreeTools(GitOperations git)
    {
        ArgumentNullException.ThrowIfNull(git);
        _git = git;
    }

    [McpServerTool(Name = "spectree_onboard")]
    [Description("Generate a SpecTree onboarding tree for a repo alias into <repo>/.spectree (or outputDir). dryRun reports the plan without running the pipeline.")]
    public async Task<string> OnboardAsync(string repo, bool dryRun = false, string? outputDir = null, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(repo);
        var root = _git.ResolveRepoOrThrow(repo);
        var target = string.IsNullOrWhiteSpace(outputDir) ? Path.Combine(root, ".spectree") : outputDir;
        var r = await SpecTreeService.OnboardAsync(root, target, dryRun, cancellationToken).ConfigureAwait(false);
        return JsonSerializer.Serialize(
            new { ok = true, dryRun = r.DryRun, sourceDirectory = r.SourceDirectory, outputDirectory = r.OutputDirectory, specTreeJsonPath = r.SpecTreeJsonPath, outputFileCount = r.OutputFileCount, converged = r.Converged, generations = r.Generations },
            JsonOptions);
    }

    [McpServerTool(Name = "spectree_check")]
    [Description("Run SpecTree guardrail checks (budgets, typed edges, rego policies) on a tree directory. Read-only.")]
    public async Task<string> CheckAsync(string treePath, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(treePath);
        var r = await SpecTreeService.CheckAsync(treePath, cancellationToken).ConfigureAwait(false);
        return JsonSerializer.Serialize(
            new { ok = r.Ok, treePath = r.TreePath, violationCount = r.Violations.Count, violations = r.Violations },
            JsonOptions);
    }

    [McpServerTool(Name = "spectree_status")]
    [Description("Summarize a SpecTree tree: node count, max depth, hierarchy policy, guardrail violations. Read-only.")]
    public async Task<string> StatusAsync(string treePath, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(treePath);
        var r = await SpecTreeService.StatusAsync(treePath, cancellationToken).ConfigureAwait(false);
        return JsonSerializer.Serialize(
            new { ok = r.Ok, treePath = r.TreePath, nodeCount = r.NodeCount, maxDepth = r.MaxDepth, hasPolicy = r.HasPolicy, violationCount = r.Violations.Count, violations = r.Violations },
            JsonOptions);
    }
}