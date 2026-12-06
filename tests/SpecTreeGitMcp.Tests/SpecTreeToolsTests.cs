using System.Text.Json;

using SpecTreeGitMcp.Domain;
using SpecTreeGitMcp.Git;
using SpecTreeGitMcp.Mcp;

using Xunit;

namespace SpecTreeGitMcp.Tests;

public sealed class SpecTreeToolsTests
{
    private static readonly string[] InitArgs = ["init"];

    private static readonly string[] ValidTreeJson = [
        "{\"schemaVersion\":\"1.0\",\"generatedAtUtc\":\"2026-01-01T00:00:00Z\",\"sourceCodeDirectory\":\"x\",\"hierarchyPolicy\":{},\"roots\":[{\"id\":\"root\",\"name\":\"Root\",\"componentId\":\"c\",\"filePath\":\"root.md\",\"outputFileName\":\"root.md\",\"metadata\":{},\"children\":[]}],\"metrics\":{}}"
    ];

    private static void DeleteTree(string root)
    {
        foreach (var file in Directory.EnumerateFiles(root, "*", SearchOption.AllDirectories))
        {
            File.SetAttributes(file, FileAttributes.Normal);
        }

        Directory.Delete(root, recursive: true);
    }

    [Fact]
    public async Task Check_missing_spectree_json_reports_violation()
    {
        var dir = Path.Combine(Path.GetTempPath(), $"sgt-tree-{Guid.NewGuid():N}");
        Directory.CreateDirectory(dir);
        try
        {
            var proc = new GitProcess("git", 30, 1024 * 1024);
            var ops = new GitOperations(proc, new RepoScope(Array.Empty<RepoRoot>()));
            var tools = new SpecTreeTools(ops);
            var json = await tools.CheckAsync(dir);
            using var doc = JsonDocument.Parse(json);
            Assert.False(doc.RootElement.GetProperty("ok").GetBoolean());
            Assert.True(doc.RootElement.GetProperty("violationCount").GetInt32() > 0);

            var status = await tools.StatusAsync(dir);
            using var statusDoc = JsonDocument.Parse(status);
            Assert.False(statusDoc.RootElement.GetProperty("ok").GetBoolean());
            Assert.Equal(0, statusDoc.RootElement.GetProperty("nodeCount").GetInt32());
        }
        finally
        {
            DeleteTree(dir);
        }
    }

    [Fact]
    public async Task Check_valid_tree_passes_and_status_counts_nodes()
    {
        var dir = Path.Combine(Path.GetTempPath(), $"sgt-tree-{Guid.NewGuid():N}");
        Directory.CreateDirectory(dir);
        try
        {
            await File.WriteAllTextAsync(Path.Combine(dir, "spectree.json"), ValidTreeJson[0]);
            await File.WriteAllTextAsync(Path.Combine(dir, "root.md"), "# Root\nhello\n");
            var proc = new GitProcess("git", 30, 1024 * 1024);
            var ops = new GitOperations(proc, new RepoScope(Array.Empty<RepoRoot>()));
            var tools = new SpecTreeTools(ops);

            var json = await tools.CheckAsync(dir);
            using var doc = JsonDocument.Parse(json);
            Assert.True(doc.RootElement.GetProperty("ok").GetBoolean(), json);

            var status = await tools.StatusAsync(dir);
            using var statusDoc = JsonDocument.Parse(status);
            Assert.True(statusDoc.RootElement.GetProperty("ok").GetBoolean(), status);
            Assert.Equal(1, statusDoc.RootElement.GetProperty("nodeCount").GetInt32());
            Assert.Equal(0, statusDoc.RootElement.GetProperty("maxDepth").GetInt32());
        }
        finally
        {
            DeleteTree(dir);
        }
    }

    [Fact]
    public async Task Onboard_dry_run_reports_plan_without_executing()
    {
        var root = Path.Combine(Path.GetTempPath(), $"sgt-onb-{Guid.NewGuid():N}");
        Directory.CreateDirectory(root);
        try
        {
            var proc = new GitProcess("git", 30, 1024 * 1024);
            await proc.RunAsync(root, InitArgs);
            var ops = new GitOperations(proc, new RepoScope(new[] { new RepoRoot(root, "testrepo") }));
            var tools = new SpecTreeTools(ops);
            var json = await tools.OnboardAsync("testrepo", dryRun: true);
            using var doc = JsonDocument.Parse(json);
            Assert.True(doc.RootElement.GetProperty("ok").GetBoolean());
            Assert.True(doc.RootElement.GetProperty("dryRun").GetBoolean());
            Assert.EndsWith(".spectree", doc.RootElement.GetProperty("outputDirectory").GetString());
        }
        finally
        {
            DeleteTree(root);
        }
    }
}