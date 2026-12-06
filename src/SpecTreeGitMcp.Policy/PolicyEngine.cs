using System.Text.RegularExpressions;

using SpecTreeGitMcp.Domain;

namespace SpecTreeGitMcp.Policy;

public sealed class PolicyEngine
{
    public static readonly IReadOnlySet<string> Vocabulary = new HashSet<string>(StringComparer.Ordinal)
    {
        "status", "diff", "log", "show", "branch_list", "remote_list",
        "add", "commit", "checkout", "branch_create", "branch_delete",
        "push", "pull", "merge", "stash",
        "pr_create", "pr_list", "pr_checks"
    };

    private readonly ConfigLoadResult _load;

    public PolicyEngine(ConfigLoadResult load) => _load = load;

    public PolicyDecision Decide(string actor, string command, IReadOnlyDictionary<string, object?> args)
    {
        if (!_load.Valid)
        {
            return Deny("config-invalid", "configuration is invalid; all operations are denied");
        }

        if (!Vocabulary.Contains(command))
        {
            return Deny("unknown-command", $"command '{command}' is not in the allowed vocabulary");
        }

        if (!_load.Config.Actors.TryGetValue(actor, out var actorConfig))
        {
            return Deny("unknown-actor", $"actor '{actor}' is not configured");
        }

        var allowed = actorConfig.AllowedCommands;
        if (!allowed.Contains("*") && !allowed.Contains(command))
        {
            return Deny("command-not-allowed", $"actor '{actor}' may not run '{command}'");
        }

        if (args.TryGetValue("branch", out var branchValue) && branchValue is string branch
            && actorConfig.ProtectedBranches.Contains(branch, StringComparer.Ordinal))
        {
            if (command is "push" or "merge" && actor == "agent" && actorConfig.DenyPushToProtected)
            {
                return Deny("protected-branch", $"agent may not {command} into protected branch '{branch}' (PR-only, decisions #28/#29)");
            }

            if (command == "branch_delete")
            {
                return Deny("protected-branch-delete", $"protected branch '{branch}' may not be deleted");
            }
        }

        if (command == "commit" && actorConfig.CommitMessagePattern is { } pattern
            && args.TryGetValue("message", out var messageValue) && messageValue is string message
            && !Regex.IsMatch(message, pattern))
        {
            return Deny("commit-message-pattern", "commit message does not match the required 'Title (#N)' convention");
        }

        if (command == "pr_create")
        {
            if (args.TryGetValue("branch", out var headValue) && headValue is string head
                && actorConfig.ProtectedBranches.Contains(head, StringComparer.Ordinal))
            {
                return Deny("protected-branch", $"PR head '{head}' is a protected branch; open PRs from a feature branch");
            }

            if (actorConfig.CommitMessagePattern is { } prPattern
                && args.TryGetValue("title", out var titleValue) && titleValue is string prTitle
                && !Regex.IsMatch(prTitle, prPattern))
            {
                return Deny("pr-title-pattern", "PR title does not match the required 'Title (#N)' convention");
            }

            if (actorConfig.RequireAdrCitationInPrBody
                && args.TryGetValue("body", out var bodyValue) && bodyValue is string prBody
                && AdrGate.FindCitations(prBody).Count == 0)
            {
                return Deny("adr-citation-required", "PR body must cite a governing ADR-#### (gate.rego semantics)");
            }
        }

        return new PolicyDecision(true, "allowed", "allow");
    }

    private static PolicyDecision Deny(string rule, string reason) => new(false, reason, rule);
}