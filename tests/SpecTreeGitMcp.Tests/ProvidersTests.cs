using System.Net;

using SpecTreeGitMcp.Audit;
using SpecTreeGitMcp.Domain;
using SpecTreeGitMcp.Git;
using SpecTreeGitMcp.Mcp;
using SpecTreeGitMcp.Policy;
using SpecTreeGitMcp.Providers;

using Xunit;

namespace SpecTreeGitMcp.Tests;

public sealed class ProvidersTests
{
    private const string TokenEnv = "SGT_TEST_GITHUB_TOKEN";
    private const string TitlePattern = @"^.+\s\(#\d+\)$";

    private static readonly string[] InitArgs = ["init"];
    private static readonly string[] ConfigEmailArgs = ["config", "user.email", "test@example.com"];
    private static readonly string[] ConfigNameArgs = ["config", "user.name", "Test"];
    private static readonly string[] RemoteAddArgs = ["remote", "add", "origin", "https://github.com/acme/widgets.git"];

    private sealed class FakeHandler : HttpMessageHandler
    {
        private readonly Func<HttpRequestMessage, string, HttpResponseMessage> _responder;

        public FakeHandler(Func<HttpRequestMessage, string, HttpResponseMessage> responder) => _responder = responder;

        public List<string> Requests { get; } = new();

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            var body = request.Content is null ? string.Empty : await request.Content.ReadAsStringAsync(cancellationToken);
            Requests.Add(request.Method.Method + " " + request.RequestUri + " auth=" + request.Headers.Authorization + " body=" + body);
            return _responder(request, body);
        }
    }

    private static HttpResponseMessage Json(HttpStatusCode code, string json) =>
        new(code) { Content = new StringContent(json, System.Text.Encoding.UTF8, "application/json") };

    private static void DeleteTree(string root)
    {
        foreach (var file in Directory.EnumerateFiles(root, "*", SearchOption.AllDirectories))
        {
            File.SetAttributes(file, FileAttributes.Normal);
        }

        Directory.Delete(root, recursive: true);
    }

    private static async Task<(string Root, GitOperations Ops)> CreateRepoAsync()
    {
        var root = Path.Combine(Path.GetTempPath(), "sgt-prov-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(root);
        var proc = new GitProcess("git", 30, 1024 * 1024);
        await proc.RunAsync(root, InitArgs);
        await proc.RunAsync(root, ConfigEmailArgs);
        await proc.RunAsync(root, ConfigNameArgs);
        await proc.RunAsync(root, RemoteAddArgs);
        var ops = new GitOperations(proc, new RepoScope(new[] { new RepoRoot(root, "widgets") }));
        return (root, ops);
    }

    private static PolicyEngine CreateEngine()
    {
        var config = new ServerConfig();
        config.Actors["agent"] = new ActorConfig
        {
            AllowedCommands = new List<string> { "pr_create", "pr_list", "pr_checks" },
            ProtectedBranches = new List<string> { "main", "master" },
            CommitMessagePattern = TitlePattern,
            RequireAdrCitationInPrBody = true
        };
        return new PolicyEngine(new ConfigLoadResult(config, true, new List<string>()));
    }

    private static Dictionary<string, object?> PrArgs(string head, string title, string body) =>
        new(StringComparer.Ordinal)
        {
            ["branch"] = head,
            ["base"] = "main",
            ["title"] = title,
            ["body"] = body
        };

    [Fact]
    public void TryParseOwnerRepo_handles_https_and_ssh()
    {
        Assert.True(GitHubProvider.TryParseOwnerRepo("https://github.com/acme/widgets.git", out var owner, out var repo));
        Assert.Equal("acme", owner);
        Assert.Equal("widgets", repo);
        Assert.True(GitHubProvider.TryParseOwnerRepo("git@github.com:acme/widgets.git", out var sshOwner, out var sshRepo));
        Assert.Equal("acme", sshOwner);
        Assert.Equal("widgets", sshRepo);
        Assert.False(GitHubProvider.TryParseOwnerRepo("https://gitlab.com/acme/widgets.git", out _, out _));
    }

    [Fact]
    public async Task Create_pr_posts_payload_and_parses_response()
    {
        var (root, ops) = await CreateRepoAsync();
        Environment.SetEnvironmentVariable(TokenEnv, "sgt-secret");
        try
        {
            var handler = new FakeHandler((_, _) => Json(HttpStatusCode.Created,
                "{\"number\":42,\"title\":\"M7: provider (#19)\",\"state\":\"open\",\"html_url\":\"https://github.com/acme/widgets/pull/42\",\"head\":{\"ref\":\"feature/x\"},\"base\":{\"ref\":\"main\"}}"));
            var provider = new GitHubProvider(new HttpClient(handler), ops, tokenEnvVar: TokenEnv);
            var pr = await provider.CreatePullRequestAsync("widgets", "feature/x", "main", "M7: provider (#19)", "body", dryRun: false);
            Assert.Equal(42, pr.Number);
            Assert.Equal("open", pr.State);
            Assert.Equal("feature/x", pr.HeadBranch);
            Assert.Equal("main", pr.BaseBranch);
            var request = Assert.Single(handler.Requests);
            Assert.Contains("POST", request);
            Assert.Contains("/repos/acme/widgets/pulls", request);
            Assert.Contains("Bearer sgt-secret", request);
            Assert.Contains("feature/x", request);
        }
        finally
        {
            Environment.SetEnvironmentVariable(TokenEnv, null);
            DeleteTree(root);
        }
    }

    [Fact]
    public async Task List_prs_parses_array()
    {
        var (root, ops) = await CreateRepoAsync();
        Environment.SetEnvironmentVariable(TokenEnv, "sgt-secret");
        try
        {
            var handler = new FakeHandler((_, _) => Json(HttpStatusCode.OK,
                "[{\"number\":1,\"title\":\"A (#1)\",\"state\":\"open\",\"html_url\":\"u1\",\"head\":{\"ref\":\"a\"},\"base\":{\"ref\":\"main\"}},{\"number\":2,\"title\":\"B (#2)\",\"state\":\"closed\",\"html_url\":\"u2\",\"head\":{\"ref\":\"b\"},\"base\":{\"ref\":\"main\"}}]"));
            var provider = new GitHubProvider(new HttpClient(handler), ops, tokenEnvVar: TokenEnv);
            var prs = await provider.ListPullRequestsAsync("widgets", "all");
            Assert.Equal(2, prs.Count);
            Assert.Equal(2, prs[1].Number);
            Assert.Contains("state=all", Assert.Single(handler.Requests));
        }
        finally
        {
            Environment.SetEnvironmentVariable(TokenEnv, null);
            DeleteTree(root);
        }
    }

    [Fact]
    public async Task Checks_parse_check_runs()
    {
        var (root, ops) = await CreateRepoAsync();
        Environment.SetEnvironmentVariable(TokenEnv, "sgt-secret");
        try
        {
            var handler = new FakeHandler((_, _) => Json(HttpStatusCode.OK,
                "{\"check_runs\":[{\"name\":\"build\",\"status\":\"completed\",\"conclusion\":\"success\",\"html_url\":\"c1\"}]}"));
            var provider = new GitHubProvider(new HttpClient(handler), ops, tokenEnvVar: TokenEnv);
            var checks = await provider.GetPullRequestChecksAsync("widgets", 42);
            var check = Assert.Single(checks);
            Assert.Equal("build", check.Name);
            Assert.Equal("success", check.Conclusion);
            Assert.Contains("/pulls/42/check-runs", Assert.Single(handler.Requests));
        }
        finally
        {
            Environment.SetEnvironmentVariable(TokenEnv, null);
            DeleteTree(root);
        }
    }

    [Fact]
    public async Task Dry_run_makes_no_http_call()
    {
        var (root, ops) = await CreateRepoAsync();
        Environment.SetEnvironmentVariable(TokenEnv, "sgt-secret");
        try
        {
            var handler = new FakeHandler((_, _) => throw new InvalidOperationException("no http expected in dry-run"));
            var provider = new GitHubProvider(new HttpClient(handler), ops, tokenEnvVar: TokenEnv);
            var pr = await provider.CreatePullRequestAsync("widgets", "feature/x", "main", "M7: provider (#19)", "body", dryRun: true);
            Assert.Equal("dry-run", pr.State);
            Assert.Empty(handler.Requests);
        }
        finally
        {
            Environment.SetEnvironmentVariable(TokenEnv, null);
            DeleteTree(root);
        }
    }

    [Fact]
    public async Task Missing_token_throws()
    {
        var (root, ops) = await CreateRepoAsync();
        Environment.SetEnvironmentVariable(TokenEnv, null);
        try
        {
            var handler = new FakeHandler((_, _) => Json(HttpStatusCode.OK, "[]"));
            var provider = new GitHubProvider(new HttpClient(handler), ops, tokenEnvVar: TokenEnv);
            await Assert.ThrowsAsync<InvalidOperationException>(
                () => provider.CreatePullRequestAsync("widgets", "feature/x", "main", "M7: provider (#19)", "body", dryRun: false));
        }
        finally
        {
            DeleteTree(root);
        }
    }

    [Fact]
    public void Pr_create_denied_when_head_is_protected()
    {
        var engine = CreateEngine();
        var decision = engine.Decide("agent", "pr_create", PrArgs("main", "M7: provider (#19)", "per ADR-0008"));
        Assert.False(decision.Allow);
        Assert.Equal("protected-branch", decision.Rule);
    }

    [Fact]
    public void Pr_create_denied_when_title_violates_pattern()
    {
        var engine = CreateEngine();
        var decision = engine.Decide("agent", "pr_create", PrArgs("feature/x", "no pr suffix", "per ADR-0008"));
        Assert.False(decision.Allow);
        Assert.Equal("pr-title-pattern", decision.Rule);
    }

    [Fact]
    public void Pr_create_denied_without_adr_citation()
    {
        var engine = CreateEngine();
        var decision = engine.Decide("agent", "pr_create", PrArgs("feature/x", "M7: provider (#19)", "no citation here"));
        Assert.False(decision.Allow);
        Assert.Equal("adr-citation-required", decision.Rule);
    }

    [Fact]
    public void Pr_create_allowed_with_title_pattern_and_adr_citation()
    {
        var engine = CreateEngine();
        var decision = engine.Decide("agent", "pr_create", PrArgs("feature/x", "M7: provider (#19)", "governed by ADR-0008"));
        Assert.True(decision.Allow);
    }

    [Fact]
    public async Task Service_pr_create_dry_run_allowed_with_known_adr()
    {
        var (root, ops) = await CreateRepoAsync();
        var adrDir = Path.Combine(root, "docs", "adrs");
        Directory.CreateDirectory(adrDir);
        File.WriteAllText(Path.Combine(adrDir, "ADR-0008.md"), "---\nid: ADR-0008\nstatus: accepted\n---\n");
        Environment.SetEnvironmentVariable(TokenEnv, "sgt-secret");
        var audit = new AuditLog(Path.Combine(root, "audit.jsonl"));
        try
        {
            var handler = new FakeHandler((_, _) => throw new InvalidOperationException("no http expected in dry-run"));
            var provider = new GitHubProvider(new HttpClient(handler), ops, tokenEnvVar: TokenEnv);
            var svc = new ProviderToolService(ops, provider, CreateEngine(), audit, "agent");
            var outcome = await svc.CreatePrAsync("widgets", "feature/x", "M7: provider (#19)", "Closes #19. Governed by ADR-0008", "main", dryRun: true);
            Assert.True(outcome.Allowed);
            Assert.True(outcome.DryRun);
            Assert.NotNull(outcome.Pr);
            Assert.Equal("dry-run", outcome.Pr!.State);
            Assert.Empty(handler.Requests);
        }
        finally
        {
            audit.Dispose();
            Environment.SetEnvironmentVariable(TokenEnv, null);
            DeleteTree(root);
        }
    }

    [Fact]
    public async Task Service_pr_create_denied_on_unknown_adr_citation()
    {
        var (root, ops) = await CreateRepoAsync();
        var adrDir = Path.Combine(root, "docs", "adrs");
        Directory.CreateDirectory(adrDir);
        File.WriteAllText(Path.Combine(adrDir, "ADR-0008.md"), "---\nid: ADR-0008\nstatus: accepted\n---\n");
        Environment.SetEnvironmentVariable(TokenEnv, "sgt-secret");
        var audit = new AuditLog(Path.Combine(root, "audit.jsonl"));
        try
        {
            var handler = new FakeHandler((_, _) => throw new InvalidOperationException("no http expected when denied"));
            var provider = new GitHubProvider(new HttpClient(handler), ops, tokenEnvVar: TokenEnv);
            var svc = new ProviderToolService(ops, provider, CreateEngine(), audit, "agent");
            var outcome = await svc.CreatePrAsync("widgets", "feature/x", "M7: provider (#19)", "per ADR-9999", "main", dryRun: true);
            Assert.False(outcome.Allowed);
            Assert.Equal("adr-citation-unknown", outcome.Decision);
            Assert.NotEmpty(outcome.AdrFindings);
            Assert.Null(outcome.Pr);
            Assert.Empty(handler.Requests);
        }
        finally
        {
            audit.Dispose();
            Environment.SetEnvironmentVariable(TokenEnv, null);
            DeleteTree(root);
        }
    }
}