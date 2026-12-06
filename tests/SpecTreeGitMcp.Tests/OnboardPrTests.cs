using System.Net;

using SpecTreeGitMcp.Audit;
using SpecTreeGitMcp.Domain;
using SpecTreeGitMcp.Git;
using SpecTreeGitMcp.Mcp;
using SpecTreeGitMcp.Policy;
using SpecTreeGitMcp.Providers;

using Xunit;

namespace SpecTreeGitMcp.Tests;

public sealed class OnboardPrTests
{
    private const string TokenEnv = "SGT_TEST_GITHUB_TOKEN";
    private const string TitlePattern = @"^.+\s\(#\d+\)$";

    private static readonly string[] InitArgs = ["init"];
    private static readonly string[] ConfigEmailArgs = ["config", "user.email", "test@example.com"];
    private static readonly string[] ConfigNameArgs = ["config", "user.name", "Test"];
    private static readonly string[] RemoteAddArgs = ["remote", "add", "origin", "https://github.com/acme/widgets.git"];
    private static readonly string[] ExpectedCommands = ["checkout", "add", "commit", "push", "pr_create"];

    private sealed class FakeHandler : HttpMessageHandler
    {
        private readonly Func<HttpRequestMessage, string, HttpResponseMessage> _responder;

        public FakeHandler(Func<HttpRequestMessage, string, HttpResponseMessage> responder) => _responder = responder;

        public List<string> Requests { get; } = new();

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            var body = request.Content is null ? string.Empty : await request.Content.ReadAsStringAsync(cancellationToken);
            Requests.Add(request.Method.Method + " " + request.RequestUri);
            return _responder(request, body);
        }
    }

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
        var root = Path.Combine(Path.GetTempPath(), "sgt-m8-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(root);
        var proc = new GitProcess("git", 30, 1024 * 1024);
        await proc.RunAsync(root, InitArgs);
        await proc.RunAsync(root, ConfigEmailArgs);
        await proc.RunAsync(root, ConfigNameArgs);
        await proc.RunAsync(root, RemoteAddArgs);
        var adrDir = Path.Combine(root, "docs", "adrs");
        Directory.CreateDirectory(adrDir);
        File.WriteAllText(Path.Combine(adrDir, "ADR-0005.md"), "---\nid: ADR-0005\nstatus: accepted\n---\n");
        File.WriteAllText(Path.Combine(adrDir, "ADR-0008.md"), "---\nid: ADR-0008\nstatus: accepted\n---\n");
        var ops = new GitOperations(proc, new RepoScope(new[] { new RepoRoot(root, "widgets") }));
        return (root, ops);
    }

    private static PolicyEngine CreateEngine(bool allowPush = true)
    {
        var commands = new List<string> { "checkout", "add", "commit", "pr_create", "pr_list", "pr_checks" };
        if (allowPush)
        {
            commands.Add("push");
        }

        var config = new ServerConfig();
        config.Actors["agent"] = new ActorConfig
        {
            AllowedCommands = commands,
            ProtectedBranches = new List<string> { "main", "master" },
            CommitMessagePattern = TitlePattern,
            RequireAdrCitationInPrBody = true
        };
        return new PolicyEngine(new ConfigLoadResult(config, true, new List<string>()));
    }

    private static (OnboardPrService Service, FakeHandler Handler) CreateService(GitOperations ops, AuditLog audit, PolicyEngine engine)
    {
        Environment.SetEnvironmentVariable(TokenEnv, "sgt-secret");
        var handler = new FakeHandler((_, _) => throw new InvalidOperationException("no http expected in dry-run"));
        var provider = new GitHubProvider(new HttpClient(handler), ops, tokenEnvVar: TokenEnv);
        var gitTools = new GitToolService(ops, engine, audit, "agent");
        var providerTools = new ProviderToolService(ops, provider, engine, audit, "agent");
        return (new OnboardPrService(ops, gitTools, providerTools), handler);
    }

    [Fact]
    public async Task Dry_run_plans_all_steps_and_opens_no_pr_over_http()
    {
        var (root, ops) = await CreateRepoAsync();
        var audit = new AuditLog(Path.Combine(root, "audit.jsonl"));
        try
        {
            var (service, handler) = CreateService(ops, audit, CreateEngine());
            var outcome = await service.RunAsync("widgets", 22, dryRun: true);
            Assert.True(outcome.Completed);
            Assert.True(outcome.DryRun);
            Assert.Equal("spectree/onboard-22", outcome.Branch);
            Assert.Equal("chore: onboard SpecTree (#22)", outcome.Title);
            Assert.Equal(5, outcome.Steps.Count);
            Assert.All(outcome.Steps, s => Assert.True(s.Allowed));
            Assert.Equal(ExpectedCommands, outcome.Steps.Select(s => s.Command).ToArray());
            Assert.NotNull(outcome.Pr);
            Assert.True(outcome.Pr!.Allowed);
            Assert.Equal("dry-run", outcome.Pr.Pr!.State);
            Assert.Empty(handler.Requests);
            var branches = await ops.BranchListAsync("widgets", all: true);
            Assert.DoesNotContain("spectree/onboard-22", branches.StdOut);
        }
        finally
        {
            audit.Dispose();
            Environment.SetEnvironmentVariable(TokenEnv, null);
            DeleteTree(root);
        }
    }

    [Fact]
    public async Task Push_denied_stops_before_pr()
    {
        var (root, ops) = await CreateRepoAsync();
        var audit = new AuditLog(Path.Combine(root, "audit.jsonl"));
        try
        {
            var (service, handler) = CreateService(ops, audit, CreateEngine(allowPush: false));
            var outcome = await service.RunAsync("widgets", 22, dryRun: true);
            Assert.False(outcome.Completed);
            Assert.Equal(4, outcome.Steps.Count);
            var push = outcome.Steps[3];
            Assert.Equal("push", push.Command);
            Assert.False(push.Allowed);
            Assert.Equal("command-not-allowed", push.Decision);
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

    [Fact]
    public async Task Output_dir_outside_repo_root_throws()
    {
        var (root, ops) = await CreateRepoAsync();
        var audit = new AuditLog(Path.Combine(root, "audit.jsonl"));
        try
        {
            var (service, _) = CreateService(ops, audit, CreateEngine());
            await Assert.ThrowsAsync<InvalidOperationException>(
                () => service.RunAsync("widgets", 22, outputDir: Path.GetTempPath(), dryRun: true));
        }
        finally
        {
            audit.Dispose();
            Environment.SetEnvironmentVariable(TokenEnv, null);
            DeleteTree(root);
        }
    }
}