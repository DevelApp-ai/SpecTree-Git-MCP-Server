using SpecTreeGitMcp.Domain;

using SpecTreeGitMcp.Policy;

using Xunit;

namespace SpecTreeGitMcp.Tests;

public sealed class PolicyEngineTests
{
    private static readonly IReadOnlyDictionary<string, object?> NoArgs =
        new Dictionary<string, object?>(StringComparer.Ordinal);

    private static PolicyEngine CreateEngine()
    {
        var json = """
        {
          "repoRoots": [],
          "actors": {
            "agent": {
              "allowedCommands": ["status", "push", "commit"],
              "protectedBranches": ["main", "master"],
              "denyPushToProtected": true,
              "commitMessagePattern": "^.+ \\(#\\d+\\)$",
              "requireAdrCitationInPrBody": true
            },
            "human": {
              "allowedCommands": ["*"],
              "protectedBranches": ["main"],
              "denyPushToProtected": false
            }
          },
          "audit": { "path": "audit.jsonl", "maxBytes": 10485760 },
          "git": { "exe": "git", "timeoutSeconds": 30, "maxOutputBytes": 1048576 }
        }
        """;
        var path = Path.Combine(Path.GetTempPath(), $"sgt-test-{Guid.NewGuid():N}.json");
        File.WriteAllText(path, json);
        try
        {
            return new PolicyEngine(ConfigLoader.Load(path));
        }
        finally
        {
            File.Delete(path);
        }
    }

    [Fact]
    public void Unknown_command_is_denied()
    {
        var engine = CreateEngine();
        var decision = engine.Decide("agent", "clean", NoArgs);
        Assert.False(decision.Allow);
        Assert.Equal("unknown-command", decision.Rule);
    }

    [Fact]
    public void Command_not_in_actor_allowlist_is_denied()
    {
        var engine = CreateEngine();
        var decision = engine.Decide("agent", "log", NoArgs);
        Assert.False(decision.Allow);
        Assert.Equal("command-not-allowed", decision.Rule);
    }

    [Fact]
    public void Agent_push_to_main_is_denied()
    {
        var engine = CreateEngine();
        var args = new Dictionary<string, object?>(StringComparer.Ordinal) { ["branch"] = "main" };
        var decision = engine.Decide("agent", "push", args);
        Assert.False(decision.Allow);
        Assert.Equal("protected-branch", decision.Rule);
    }

    [Fact]
    public void Agent_push_to_feature_branch_is_allowed()
    {
        var engine = CreateEngine();
        var args = new Dictionary<string, object?>(StringComparer.Ordinal) { ["branch"] = "feature/x" };
        var decision = engine.Decide("agent", "push", args);
        Assert.True(decision.Allow);
    }

    [Fact]
    public void Human_push_to_main_is_allowed_by_default()
    {
        var engine = CreateEngine();
        var args = new Dictionary<string, object?>(StringComparer.Ordinal) { ["branch"] = "main" };
        var decision = engine.Decide("human", "push", args);
        Assert.True(decision.Allow);
    }

    [Fact]
    public void Commit_message_pattern_is_enforced_for_agent()
    {
        var engine = CreateEngine();
        var bad = new Dictionary<string, object?>(StringComparer.Ordinal) { ["message"] = "fix stuff" };
        var badDecision = engine.Decide("agent", "commit", bad);
        Assert.False(badDecision.Allow);
        Assert.Equal("commit-message-pattern", badDecision.Rule);

        var good = new Dictionary<string, object?>(StringComparer.Ordinal) { ["message"] = "Fix stuff (#12)" };
        var goodDecision = engine.Decide("agent", "commit", good);
        Assert.True(goodDecision.Allow);
    }

    [Fact]
    public void Invalid_config_denies_everything()
    {
        var missing = Path.Combine(Path.GetTempPath(), $"sgt-missing-{Guid.NewGuid():N}.json");
        var engine = new PolicyEngine(ConfigLoader.Load(missing));
        var decision = engine.Decide("human", "status", NoArgs);
        Assert.False(decision.Allow);
        Assert.Equal("config-invalid", decision.Rule);
    }
}