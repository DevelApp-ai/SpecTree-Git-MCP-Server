using SpecTreeGitMcp.Domain;

using SpecTreeGitMcp.Git;

using Xunit;

namespace SpecTreeGitMcp.Tests;

public sealed class GitOperationsTests
{
    private static readonly string[] InitArgs = ["init"];
    private static readonly string[] ConfigEmailArgs = ["config", "user.email", "test@example.com"];
    private static readonly string[] ConfigNameArgs = ["config", "user.name", "Test"];
    private static readonly string[] AddArgs = ["add", "a.txt"];
    private static readonly string[] CommitArgs = ["commit", "-m", "Init (#1)"];
    private static readonly string[] BranchFeatureArgs = ["branch", "feature/x"];


    private static void DeleteTree(string root)
    {
        // git object files are read-only on Windows; clear the flag before deleting
        foreach (var file in Directory.EnumerateFiles(root, "*", SearchOption.AllDirectories))
        {
            File.SetAttributes(file, FileAttributes.Normal);
        }

        Directory.Delete(root, recursive: true);
    }

    private static async Task<(string Root, GitOperations Ops, GitProcess Proc)> CreateRepoAsync()
    {
        var root = Path.Combine(Path.GetTempPath(), $"sgt-repo-{Guid.NewGuid():N}");
        Directory.CreateDirectory(root);
        var proc = new GitProcess("git", 30, 1024 * 1024);
        await proc.RunAsync(root, InitArgs);
        await proc.RunAsync(root, ConfigEmailArgs);
        await proc.RunAsync(root, ConfigNameArgs);
        await File.WriteAllTextAsync(Path.Combine(root, "a.txt"), "hello");
        await proc.RunAsync(root, AddArgs);
        var commit = await proc.RunAsync(root, CommitArgs);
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
            DeleteTree(root);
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
            DeleteTree(root);
        }
    }

    [Fact]
    public async Task Branch_list_contains_created_branch()
    {
        var (root, ops, proc) = await CreateRepoAsync();
        try
        {
            var created = await proc.RunAsync(root, BranchFeatureArgs);
            Assert.True(created.Success, created.StdErr);
            var result = await ops.BranchListAsync("testrepo", all: true);
            Assert.True(result.Success, result.StdErr);
            Assert.Contains("feature/x", result.StdOut);
        }
        finally
        {
            DeleteTree(root);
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
            DeleteTree(root);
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
            DeleteTree(root);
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
            DeleteTree(root);
        }
    }
}