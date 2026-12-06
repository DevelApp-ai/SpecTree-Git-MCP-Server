using SpecTreeGitMcp.Domain;

using SpecTreeGitMcp.Git;

using Xunit;

namespace SpecTreeGitMcp.Tests;

public sealed class RepoScopeTests
{
    private static string TempRoot() => Path.Combine(Path.GetTempPath(), $"sgt-scope-{Guid.NewGuid():N}");

    [Fact]
    public void ResolveRepo_by_alias_and_by_path()
    {
        var root = TempRoot();
        var scope = new RepoScope(new[] { new RepoRoot(root, "myrepo") });
        Assert.Equal(Path.GetFullPath(root), scope.ResolveRepo("myrepo"));
        Assert.Equal(Path.GetFullPath(root), scope.ResolveRepo(root));
    }

    [Fact]
    public void ResolveRepo_unknown_returns_null()
    {
        var scope = new RepoScope(new[] { new RepoRoot(TempRoot(), "myrepo") });
        Assert.Null(scope.ResolveRepo("other"));
    }

    [Fact]
    public void IsInsideRoot_allows_child_and_rejects_escape()
    {
        var root = Path.GetFullPath(TempRoot());
        var scope = new RepoScope(new[] { new RepoRoot(root, null) });
        Assert.True(RepoScope.IsInsideRoot(root, Path.Combine(root, "src", "a.cs"), out _));
        Assert.False(RepoScope.IsInsideRoot(root, Path.Combine(root, "..", "outside.cs"), out _));
    }
}