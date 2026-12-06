using System.Globalization;

using SpecTreeGitMcp.Domain;
using SpecTreeGitMcp.Git;
using SpecTreeGitMcp.Providers;
using SpecTreeGitMcp.SpecTree;

namespace SpecTreeGitMcp.Mcp;

public sealed record OnboardPrStep(string Command, bool Allowed, string Decision, bool DryRun, IReadOnlyList<string> Argv, bool Success, string? Error);

public sealed record OnboardPrOutcome(
    bool Completed,
    string Repo,
    string Branch,
    string Title,
    bool DryRun,
    int OutputFileCount,
    bool Converged,
    IReadOnlyList<OnboardPrStep> Steps,
    PrOutcome? Pr);

/// <summary>
/// Orchestrates the agent way of working end to end: spectree_onboard generates the
/// tree, then the change is delivered as a PR (branch, Title (#N) commit, push,
/// pr_create with ADR citation) for human review, never a push to a protected branch.
/// Every step goes through GitToolService/ProviderToolService, so each is
/// policy-decided and audited. dryRun plans all steps without executing anything.
/// </summary>
public sealed class OnboardPrService
{
    private readonly GitOperations _git;
    private readonly GitToolService _gitTools;
    private readonly ProviderToolService _providerTools;

    public OnboardPrService(GitOperations git, GitToolService gitTools, ProviderToolService providerTools)
    {
        ArgumentNullException.ThrowIfNull(git);
        ArgumentNullException.ThrowIfNull(gitTools);
        ArgumentNullException.ThrowIfNull(providerTools);
        _git = git;
        _gitTools = gitTools;
        _providerTools = providerTools;
    }

    public async Task<OnboardPrOutcome> RunAsync(string repo, int issueNumber, string baseBranch = "main", bool dryRun = false, string? outputDir = null, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(repo);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(issueNumber);
        var root = _git.ResolveRepoOrThrow(repo);
        var n = issueNumber.ToString(CultureInfo.InvariantCulture);
        var target = string.IsNullOrWhiteSpace(outputDir) ? Path.Combine(root, ".spectree") : Path.GetFullPath(outputDir);
        var relPath = Path.GetRelativePath(root, target);
        if (relPath.StartsWith("..", StringComparison.Ordinal))
        {
            throw new InvalidOperationException("outputDir must be inside the repo root");
        }

        var onboard = await SpecTreeService.OnboardAsync(root, target, dryRun, cancellationToken).ConfigureAwait(false);
        var branch = "spectree/onboard-" + n;
        var title = "chore: onboard SpecTree (#" + n + ")";
        var body = "Generates the SpecTree onboarding tree for '" + repo + "' via spectree_onboard and delivers it as a PR for human review.\n\nGoverned by ADR-0005 and ADR-0008.\n\nCloses #" + n;

        var steps = new List<OnboardPrStep>();
        PrOutcome? pr = null;

        var checkout = await _gitTools.CheckoutAsync(repo, branch, create: true, dryRun, cancellationToken).ConfigureAwait(false);
        steps.Add(ToStep("checkout", checkout));
        if (!Advance(checkout))
        {
            return Finish(repo, branch, title, dryRun, onboard, steps, pr);
        }

        var add = await _gitTools.AddAsync(repo, new[] { relPath }, dryRun, cancellationToken).ConfigureAwait(false);
        steps.Add(ToStep("add", add));
        if (!Advance(add))
        {
            return Finish(repo, branch, title, dryRun, onboard, steps, pr);
        }

        var commit = await _gitTools.CommitAsync(repo, title, dryRun, cancellationToken).ConfigureAwait(false);
        steps.Add(ToStep("commit", commit));
        if (!Advance(commit))
        {
            return Finish(repo, branch, title, dryRun, onboard, steps, pr);
        }

        var push = await _gitTools.PushAsync(repo, "origin", branch, setUpstream: true, dryRun, cancellationToken).ConfigureAwait(false);
        steps.Add(ToStep("push", push));
        if (!Advance(push))
        {
            return Finish(repo, branch, title, dryRun, onboard, steps, pr);
        }

        try
        {
            pr = await _providerTools.CreatePrAsync(repo, branch, title, body, baseBranch, dryRun, cancellationToken).ConfigureAwait(false);
            steps.Add(new OnboardPrStep("pr_create", pr.Allowed, pr.Decision, pr.DryRun, new[] { pr.Request }, pr.Allowed, null));
        }
        catch (Exception ex)
        {
            steps.Add(new OnboardPrStep("pr_create", false, "provider-error", dryRun, Array.Empty<string>(), false, ex.Message));
            return Finish(repo, branch, title, dryRun, onboard, steps, pr);
        }

        return Finish(repo, branch, title, dryRun, onboard, steps, pr);
    }

    private static OnboardPrOutcome Finish(string repo, string branch, string title, bool dryRun, SpecTreeOnboardResult onboard, List<OnboardPrStep> steps, PrOutcome? pr) =>
        new(pr is { Allowed: true }, repo, branch, title, dryRun, onboard.OutputFileCount, onboard.Converged, steps, pr);

    private static bool Advance(CommandOutcome o) =>
        o.Allowed && (o.Result is null || o.Result.Success);

    private static OnboardPrStep ToStep(string command, CommandOutcome o) =>
        new(command, o.Allowed, o.Decision, o.DryRun, o.Argv,
            o.Allowed && (o.Result is null || o.Result.Success),
            o.Result is { Success: false } r ? r.StdErr : null);
}