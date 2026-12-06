using SpecTreeGitMcp.Audit;
using SpecTreeGitMcp.Domain;
using SpecTreeGitMcp.Git;
using SpecTreeGitMcp.Mcp;
using SpecTreeGitMcp.Policy;

using Xunit;

namespace SpecTreeGitMcp.Tests;

public sealed class GitToolServiceTests
{
    private static readonly string[] InitArgs = ["init"];
    private static readonly string[] ConfigEmailArgs = ["config", "user.email", "test@example.com"];
    private static readonly string[] ConfigNameArgs = ["config", "user.name", "Test"];
    private static readonly string[] CommitArgv = ["commit", "-m", "Init (#1)"];

    private static ServerConfig TestConfig() => new()
    {
        RepoRoots = new List<RepoRootConfig>(),
        Actors = new Dictionary<string, ActorConfig>(StringComparer.Ordinal)
        {
            ["agent"] = new ActorConfig
            {
                AllowedCommands = new List<string> { "add", "commit", "push", "status" },
                ProtectedBranches = new List<string> { "main", "master" },
                DenyPushToProtected = true,
                CommitMessagePattern = "^.+ \\(#\\d+\\)$"
            },
            ["human"] = new ActorConfig
            {
                AllowedCommands = new List<string> { "*" },
                ProtectedBranches = new List<string> { "main", "master" },
                DenyPushToProtected = false
            }
        },
        Audit = new AuditConfig { Path = "audit.jsonl", MaxBytes = 1024 * 1024 },
        Git = new GitConfig { Exe = "git", TimeoutSeconds = 30, MaxOutputBytes = 1024 * 1024 }
    };

    private static async Task<(string Root, GitOperations Ops, GitToolService Service, AuditLog Audit, string AuditPath)> CreateServiceAsync(string actor)
    {
        var root = Path.Combine(Path.GetTempPath(), $"sgt-svc-{Guid.NewGuid():N}");
        Directory.CreateDirectory(root);
        var proc = new GitProcess("git", 30, 1024 * 1024);
        await proc.RunAsync(root, InitArgs);
        await proc.RunAsync(root, ConfigEmailArgs);
        await proc.RunAsync(root, ConfigNameArgs);
        await File.WriteAllTextAsync(Path.Combine(root, "a.txt"), "hello");

        var auditPath = Path.Combine(Path.GetTempPath(), $"sgt-audit-{Guid.NewGuid():N}.jsonl");
        var ops = new GitOperations(proc, new RepoScope(new[] { new RepoRoot(root, "testrepo") }));
        var engine = new PolicyEngine(new ConfigLoadResult(TestConfig(), true, new List<string>()));
        var audit = new AuditLog(auditPath);
        var service = new GitToolService(ops, engine, audit, actor);
        return (root, ops, service, audit, auditPath);
    }

    private static void DeleteTree(string root)
    {
        foreach (var file in Directory.EnumerateFiles(root, "*", SearchOption.AllDirectories))
        {
            File.SetAttributes(file, FileAttributes.Normal);
        }

        Directory.Delete(root, recursive: true);
    }

    private static List<string> ReadAuditLines(string path)
    {
        using var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
        using var reader = new StreamReader(stream);
        var lines = new List<string>();
        while (reader.ReadLine() is { } line)
        {
            lines.Add(line);
        }

        return lines;
    }

    [Fact]
    public async Task Add_and_commit_flow_executes_and_audits()
    {
        var (root, ops, service, audit, auditPath) = await CreateServiceAsync("agent");
        try
        {
            var add = await service.AddAsync("testrepo", new[] { Path.Combine(root, "a.txt") }, dryRun: false);
            Assert.True(add.Allowed);
            Assert.NotNull(add.Result);
            Assert.True(add.Result.Success, add.Result.StdErr);

            var commit = await service.CommitAsync("testrepo", "Init (#1)", dryRun: false);
            Assert.True(commit.Allowed);
            Assert.True(commit.Result!.Success, commit.Result.StdErr);

            var lines = ReadAuditLines(auditPath);
            Assert.Equal(2, lines.Length);
            Assert.Contains("\"command\":\"commit\"", lines[1]);
        }
        finally
        {
            audit.Dispose();
            DeleteTree(root);
            if (File.Exists(auditPath))
            {
                File.Delete(auditPath);
            }
        }
    }

    [Fact]
    public async Task Dry_run_reports_argv_without_executing()
    {
        var (root, ops, service, audit, auditPath) = await CreateServiceAsync("agent");
        try
        {
            var dry = await service.CommitAsync("testrepo", "Init (#1)", dryRun: true);
            Assert.True(dry.Allowed);
            Assert.True(dry.DryRun);
            Assert.Null(dry.Result);
            Assert.Equal(CommitArgv, dry.Argv);

            var log = await ops.LogAsync("testrepo", count: 10, oneline: true);
            Assert.False(log.Success); // no commits exist yet: git log fails on empty repo
        }
        finally
        {
            audit.Dispose();
            DeleteTree(root);
            if (File.Exists(auditPath))
            {
                File.Delete(auditPath);
            }
        }
    }

    [Fact]
    public async Task Agent_push_to_main_is_denied_and_audited()
    {
        var (root, ops, service, audit, auditPath) = await CreateServiceAsync("agent");
        try
        {
            var push = await service.PushAsync("testrepo", "origin", "main", setUpstream: false, dryRun: false);
            Assert.False(push.Allowed);
            Assert.Equal("protected-branch", push.Decision);
            Assert.Null(push.Result);

            var lines = ReadAuditLines(auditPath);
            Assert.Single(lines);
            Assert.Contains("\"decision\":\"protected-branch\"", lines[0]);
        }
        finally
        {
            audit.Dispose();
            DeleteTree(root);
            if (File.Exists(auditPath))
            {
                File.Delete(auditPath);
            }
        }
    }

    [Fact]
    public async Task Commit_convention_is_enforced()
    {
        var (root, ops, service, audit, auditPath) = await CreateServiceAsync("agent");
        try
        {
            var bad = await service.CommitAsync("testrepo", "no pr suffix", dryRun: false);
            Assert.False(bad.Allowed);
            Assert.Equal("commit-message-pattern", bad.Decision);
        }
        finally
        {
            audit.Dispose();
            DeleteTree(root);
            if (File.Exists(auditPath))
            {
                File.Delete(auditPath);
            }
        }
    }
}