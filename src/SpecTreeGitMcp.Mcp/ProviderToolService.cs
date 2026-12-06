using System.Security.Cryptography;
using System.Text;

using SpecTreeGitMcp.Audit;
using SpecTreeGitMcp.Domain;
using SpecTreeGitMcp.Git;
using SpecTreeGitMcp.Policy;
using SpecTreeGitMcp.Providers;

namespace SpecTreeGitMcp.Mcp;

/// <summary>
/// Policy-gated provider operations. pr_create is the approval-gate path:
/// policy first (protected head, Title (#N) title, ADR citation present),
/// then ADR citations validated against the repo's docs/adrs (unknown or
/// superseded = denial), then the provider call. Every call is audited.
/// </summary>
public sealed class ProviderToolService
{
    private readonly GitOperations _git;
    private readonly IGitProvider _provider;
    private readonly PolicyEngine _policy;
    private readonly AuditLog _audit;
    private readonly string _actor;

    public ProviderToolService(GitOperations git, IGitProvider provider, PolicyEngine policy, AuditLog audit, string actor)
    {
        ArgumentNullException.ThrowIfNull(git);
        ArgumentNullException.ThrowIfNull(provider);
        ArgumentNullException.ThrowIfNull(policy);
        ArgumentNullException.ThrowIfNull(audit);
        ArgumentException.ThrowIfNullOrWhiteSpace(actor);
        _git = git;
        _provider = provider;
        _policy = policy;
        _audit = audit;
        _actor = actor;
    }

    public async Task<PrOutcome> CreatePrAsync(string repo, string head, string title, string body, string baseBranch, bool dryRun, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(repo);
        ArgumentException.ThrowIfNullOrWhiteSpace(head);
        ArgumentException.ThrowIfNullOrWhiteSpace(title);
        var root = _git.ResolveRepoOrThrow(repo);
        var policyArgs = new Dictionary<string, object?>(StringComparer.Ordinal)
        {
            ["branch"] = head,
            ["base"] = baseBranch,
            ["title"] = title,
            ["body"] = body
        };
        var decision = _policy.Decide(_actor, "pr_create", policyArgs);
        var adrFindings = new List<string>();
        if (decision.Allow && AdrGate.FindCitations(body).Count > 0)
        {
            var adrDir = Path.Combine(root, "docs", "adrs");
            if (Directory.Exists(adrDir))
            {
                adrFindings.AddRange(AdrGate.ValidateAgainstAdrDir(body, adrDir));
            }

            if (adrFindings.Count > 0)
            {
                decision = new PolicyDecision(false, string.Join("; ", adrFindings), "adr-citation-unknown");
            }
        }

        var request = $"POST /repos/{{owner}}/{{repo}}/pulls head={head} base={baseBranch} title={title}";
        PrInfo? pr = null;
        if (decision.Allow)
        {
            pr = await _provider.CreatePullRequestAsync(repo, head, baseBranch, title, body, dryRun, cancellationToken).ConfigureAwait(false);
        }

        var outcome = new PrOutcome(decision.Allow, decision.Allow ? "allowed" : decision.Rule, dryRun, request, pr, Array.Empty<PrInfo>(), Array.Empty<CheckInfo>(), adrFindings);
        Audit("pr_create", repo, new[] { head, baseBranch, title, body }, outcome.Decision);
        return outcome;
    }

    public async Task<PrOutcome> ListPrAsync(string repo, string state, bool dryRun, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(repo);
        var policyArgs = new Dictionary<string, object?>(StringComparer.Ordinal) { ["state"] = state };
        var decision = _policy.Decide(_actor, "pr_list", policyArgs);
        IReadOnlyList<PrInfo> prs = Array.Empty<PrInfo>();
        if (decision.Allow && !dryRun)
        {
            prs = await _provider.ListPullRequestsAsync(repo, state, cancellationToken).ConfigureAwait(false);
        }

        var outcome = new PrOutcome(decision.Allow, decision.Allow ? "allowed" : decision.Rule, dryRun, $"GET /repos/{{owner}}/{{repo}}/pulls?state={state}", null, prs, Array.Empty<CheckInfo>(), Array.Empty<string>());
        Audit("pr_list", repo, new[] { state }, outcome.Decision);
        return outcome;
    }

    public async Task<PrOutcome> ChecksAsync(string repo, int prNumber, bool dryRun, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(repo);
        var policyArgs = new Dictionary<string, object?>(StringComparer.Ordinal) { ["pr"] = prNumber };
        var decision = _policy.Decide(_actor, "pr_checks", policyArgs);
        IReadOnlyList<CheckInfo> checks = Array.Empty<CheckInfo>();
        if (decision.Allow && !dryRun)
        {
            checks = await _provider.GetPullRequestChecksAsync(repo, prNumber, cancellationToken).ConfigureAwait(false);
        }

        var outcome = new PrOutcome(decision.Allow, decision.Allow ? "allowed" : decision.Rule, dryRun, $"GET /repos/{{owner}}/{{repo}}/pulls/{prNumber}/check-runs", null, Array.Empty<PrInfo>(), checks, Array.Empty<string>());
        Audit("pr_checks", repo, new[] { prNumber.ToString(System.Globalization.CultureInfo.InvariantCulture) }, outcome.Decision);
        return outcome;
    }

    private void Audit(string command, string repo, IReadOnlyList<string> args, string decision)
    {
        var bytes = SHA256.HashData(Encoding.UTF8.GetBytes(string.Join("\n", args)));
        _audit.Append(new AuditEntry(
            DateTimeOffset.UtcNow,
            _actor,
            command,
            repo,
            command,
            Convert.ToHexString(bytes)[..16],
            decision,
            null,
            0));
    }
}