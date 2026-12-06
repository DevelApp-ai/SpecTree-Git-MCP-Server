using Xunit;

namespace SpecTreeGitMcp.Tests;

public sealed class TraceabilityTests
{
    private static readonly string[] FrontMatterFields =
    [
        "id:", "title:", "status:", "date:", "author:", "tags:", "supersedes:", "related_requirements:", "governs:"
    ];

    private static string RepoRoot()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "SpecTreeGitMcp.sln")))
        {
            dir = dir.Parent;
        }

        Assert.NotNull(dir);
        return dir!.FullName;
    }

    [Fact]
    public void Every_ADR_has_required_front_matter()
    {
        var adrDir = Path.Combine(RepoRoot(), "docs", "adrs");
        var files = Directory.GetFiles(adrDir, "ADR-*.md");
        Assert.NotEmpty(files);
        foreach (var file in files)
        {
            var text = File.ReadAllText(file);
            foreach (var field in FrontMatterFields)
            {
                Assert.Contains(field, text);
            }

            Assert.Contains("status: accepted", text);
        }
    }

    [Fact]
    public void Traceability_index_references_all_ADRs_and_requirement_groups()
    {
        var root = RepoRoot();
        var index = File.ReadAllText(Path.Combine(root, "docs", "traceability", "index.md"));
        foreach (var file in Directory.GetFiles(Path.Combine(root, "docs", "adrs"), "ADR-*.md"))
        {
            Assert.Contains(Path.GetFileNameWithoutExtension(file), index);
        }

        foreach (var req in new[] { "GIT-M-001", "GIT-M-014", "GIT-S-001", "GIT-S-006", "GIT-C-001", "GIT-W-001" })
        {
            Assert.Contains(req, index);
        }
    }
}