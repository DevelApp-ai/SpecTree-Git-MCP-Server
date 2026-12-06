using System.Text.Json;

using SpecTreeGitMcp.Audit;
using SpecTreeGitMcp.Domain;
using SpecTreeGitMcp.Git;
using SpecTreeGitMcp.Mcp;
using SpecTreeGitMcp.Policy;

using Xunit;

namespace SpecTreeGitMcp.Tests;

public sealed class McpToolsTests
{
    private static readonly string[] InitArgs = ["init"];
    private static readonly string[] ConfigEmailArgs = ["config", "user.email", "test@example.com"];
    private static readonly string[] ConfigNameArgs = ["config", "user.name", "Test"];

    private static ServerConfig TestConfig(string root) => new()
    {
        RepoRoots = new List<RepoRootConfig> { new() { Path = root, Alias = "testrepo" } },
        Actors = new Dictionary<string, ActorConfig>(StringComparer.Ordinal)
        {
            ["agent"] = new ActorConfig
            {
                AllowedCommands = new List<string> { "add", "commit", "status" },
                ProtectedBranches = new List<string> { "main", "master" },
                DenyPushToProtected = true,
                CommitMessagePattern = "^.+ \\(#\\d+\\)$"
            }
        },
        Audit = new AuditConfig { Path = "audit.jsonl", MaxBytes = 1024 * 1024 },
        Git = new GitConfig { Exe = "git", TimeoutSeconds = 30, MaxOutputBytes = 1024 * 1024 }
    };

    private static async Task<(string Root, GitReadTools Reads, GitWriteTools Writes, MetaTools Meta, AuditLog Audit, string AuditPath)> CreateAsync()
    {
        var root = Path.Combine(Path.GetTempPath(), $"sgt-mcp-{Guid.NewGuid():N}");
        Directory.CreateDirectory(root);
        var proc = new GitProcess("git", 30, 1024 * 1024);
        await proc.RunAsync(root, InitArgs);
        await proc.RunAsync(root, ConfigEmailArgs);
        await proc.RunAsync(root, ConfigNameArgs);
        await File.WriteAllTextAsync(Path.Combine(root, "a.txt"), "hello");

        var auditPath = Path.Combine(Path.GetTempPath(), $"sgt-audit-{Guid.NewGuid():N}.jsonl");
        var ops = new GitOperations(proc, new RepoScope(new[] { new RepoRoot(root, "testrepo") }));
        var load = new ConfigLoadResult(TestConfig(root), true, new List<string>());
        var engine = new PolicyEngine(load);
        var audit = new AuditLog(auditPath);
        var service = new GitToolService(ops, engine, audit, "agent");
        var meta = new MetaTools(proc, null, new AuditConfig { Path = auditPath });
        return (root, new GitReadTools(ops), new GitWriteTools(service), meta, audit, auditPath);
    }

    private static void DeleteTree(string root)
    {
        foreach (var file in Directory.EnumerateFiles(root, "*", SearchOption.AllDirectories))
        {
            File.SetAttributes(file, FileAttributes.Normal);
        }

        Directory.Delete(root, recursive: true);
    }

    [Fact]
    public async Task Read_tool_status_returns_json()
    {
        var (root, reads, _, _, audit, auditPath) = await CreateAsync();
        try
        {
            var json = await reads.StatusAsync("testrepo");
            using var doc = JsonDocument.Parse(json);
            Assert.True(doc.RootElement.GetProperty("ok").GetBoolean());
            Assert.Equal("testrepo", doc.RootElement.GetProperty("repo").GetString());
            Assert.Contains("a.txt", doc.RootElement.GetProperty("stdout").GetString());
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
    public async Task Write_tool_commit_denied_without_pr_suffix()
    {
        var (root, _, writes, _, audit, auditPath) = await CreateAsync();
        try
        {
            var json = await writes.CommitAsync("testrepo", "no pr suffix");
            using var doc = JsonDocument.Parse(json);
            Assert.False(doc.RootElement.GetProperty("allowed").GetBoolean());
            Assert.Equal("commit-message-pattern", doc.RootElement.GetProperty("decision").GetString());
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
    public async Task Write_tool_commit_allowed_and_audit_tail_sees_it()
    {
        var (root, _, writes, meta, audit, auditPath) = await CreateAsync();
        try
        {
            var add = await writes.AddAsync("testrepo", new List<string> { Path.Combine(root, "a.txt") });
            using (var addDoc = JsonDocument.Parse(add))
            {
                Assert.True(addDoc.RootElement.GetProperty("allowed").GetBoolean());
            }

            var json = await writes.CommitAsync("testrepo", "Init (#1)");
            using var doc = JsonDocument.Parse(json);
            Assert.True(doc.RootElement.GetProperty("allowed").GetBoolean());
            Assert.True(doc.RootElement.GetProperty("result").GetProperty("success").GetBoolean());

            var tail = meta.AuditTail(10);
            using var tailDoc = JsonDocument.Parse(tail);
            Assert.True(tailDoc.RootElement.GetProperty("ok").GetBoolean());
            Assert.Equal(2, tailDoc.RootElement.GetProperty("count").GetInt32());
            var tailLines = tailDoc.RootElement.GetProperty("lines");
            Assert.Contains("\"command\":\"commit\"", tailLines[1].GetString());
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
    public async Task Meta_policy_validate_reports_findings()
    {
        var (root, _, _, meta, audit, auditPath) = await CreateAsync();
        try
        {
            var json = meta.PolicyValidate();
            Assert.Contains("findings", json);
            var doctor = await meta.DoctorAsync();
            using var doc = JsonDocument.Parse(doctor);
            Assert.True(doc.RootElement.GetProperty("checks").GetProperty("git").GetProperty("ok").GetBoolean());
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