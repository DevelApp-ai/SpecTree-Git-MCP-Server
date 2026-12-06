using SpecTreeGitMcp.Domain;

namespace SpecTreeGitMcp.Git;

public sealed class RepoScope
{
    private static readonly StringComparison PathComparison =
        OperatingSystem.IsWindows() ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal;

    private readonly List<RepoRoot> _roots;

    public RepoScope(IEnumerable<RepoRoot> roots)
    {
        ArgumentNullException.ThrowIfNull(roots);
        _roots = roots.Select(r => new RepoRoot(Canonicalize(r.Path), r.Alias)).ToList();
    }

    public IReadOnlyList<RepoRoot> Roots => _roots;

    public string? ResolveRepo(string repo)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(repo);
        foreach (var root in _roots)
        {
            if (string.Equals(root.Alias, repo, StringComparison.Ordinal))
            {
                return root.Path;
            }
        }

        var canonical = Canonicalize(repo);
        foreach (var root in _roots)
        {
            if (string.Equals(root.Path, canonical, PathComparison))
            {
                return root.Path;
            }
        }

        return null;
    }

    public static bool IsInsideRoot(string root, string path, out string canonicalPath)
    {
        var rootWithSeparator = root.EndsWith(Path.DirectorySeparatorChar) ? root : root + Path.DirectorySeparatorChar;
        canonicalPath = Canonicalize(path);
        return canonicalPath.StartsWith(rootWithSeparator, PathComparison)
            || string.Equals(canonicalPath, root, PathComparison);
    }

    public static string EnsureInsideRoot(string root, string path)
    {
        if (!IsInsideRoot(root, path, out var canonicalPath))
        {
            throw new InvalidOperationException($"path '{path}' escapes repo root '{root}'");
        }

        return canonicalPath;
    }

    private static string Canonicalize(string path) =>
        Path.GetFullPath(path.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar));
}