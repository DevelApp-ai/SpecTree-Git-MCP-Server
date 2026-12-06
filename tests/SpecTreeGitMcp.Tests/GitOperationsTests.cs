using SpecTreeGitMcp.Domain;

using SpecTreeGitMcp.Git;

using Xunit;

namespace SpecTreeGitMcp.Tests;

public sealed class GitOperationsTests
{
    private static async Task<(string Root, GitOperations Ops, GitProcess Proc)> CreateRepoAsync()
    {
        var root = Path.Combine(Path.GetTempPath(), $"sgt-repo-{Guid.NewGuid():N}");
        Directory.CreateDirectory(root);
        var proc = new GitProcess("git", 30, 1024 * 1024);
        await proc.RunAsync(root, new[] { "init" });
        await proc.RunAsync(root, new[] { "config", "user.email", "test@example.com" });
        await proc.RunAsync(root, new[] { "config", "user.name", "Test" });
        await File.WriteAllTextAsync(Path.Combine(root, "a.txt"), "hello");
        await proc.RunAsync(root, new[] { "add", "a.txt" });
        var commit = await proc.RunAsync(root, new[] { "commit", "-m", "Init (#1)" });
        Assert.True(commit.Success, commit.StdErr);
        var ops = new GitOperations(proc, new RepoScope(new[] { new RepoRoot(root, "testrepo") }));
        return (root, ops, proc);
    }

    [Fact]
    public async Task Status_on_clean_repo_succeeds_with_empty_porcelain()
    {
        var (root, ops, _) = await CreateRepoAsync();
        try
        {
            var result = await ops.StatusAsync("testrepo", porcelain: true);
            Assert.True(result.Success, result.StdErr);
            Assert.Equal(string.Empty, result.StdOut.Trim());
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }

    [Fact]
    public async Task Log_contains_commit_message()
    {
        var (root, ops, _) = await CreateRepoAsync();
        try
        {
            var result = await ops.LogAsync("testrepo", count: 10, oneline: true);
            Assert.True(result.Success, result.StdErr);
            Assert.Contains("Init (#1)", result.StdOut);
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }

    [Fact]
    public async Task Branch_list_contains_created_branch()
    {
        var (root, ops, proc) = await CreateRepoAsync();
        try
        {
            var created = await proc.RunAsync(root, new[] { "branch", "feature/x" });
            Assert.True(created.Success, created.StdErr);
            var result = await ops.BranchListAsync("testrepo", all: true);
            Assert.True(result.Success, result.StdErr);
            Assert.Contains("feature/x", result.StdOut);
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }

    [Fact]
    public async Task Diff_shows_modified_file()
    {
        var (root, ops, _) = await CreateRepoAsync();
        try
        {
            await File.WriteAllTextAsync(Path.Combine(root, "a.txt"), "changed");
            var result = await ops.DiffAsync("testrepo", path: null, staged: false, reference: null);
            Assert.True(result.Success, result.StdErr);
            Assert.Contains("a.txt", result.StdOut);
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }

    [Fact]
    public async Task Unknown_repo_throws()
    {
        var (root, ops, _) = await CreateRepoAsync();
        try
        {
            await Assert.ThrowsAsync<InvalidOperationException>(() => ops.StatusAsync("nope", porcelain: true));
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }

    [Fact]
    public async Task Path_escaping_repo_root_is_blocked()
    {
        var (root, ops, _) = await CreateRepoAsync();
        try
        {
            await Assert.ThrowsAsync<InvalidOperationException>(
                () => ops.DiffAsync("testrepo", Path.Combine("..", "..", "etc", "passwd"), staged: false, reference: null));
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }
}