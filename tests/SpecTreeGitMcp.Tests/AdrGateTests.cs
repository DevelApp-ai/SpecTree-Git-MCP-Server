using SpecTreeGitMcp.Policy;

using Xunit;

namespace SpecTreeGitMcp.Tests;

public sealed class AdrGateTests
{
    private static readonly string[] ExpectedIds = ["ADR-0001", "ADR-0002"];
    [Fact]
    public void FindCitations_extracts_distinct_adr_ids()
    {
        var ids = AdrGate.FindCitations("governed by ADR-0001 and ADR-0002; again ADR-0001");
        Assert.Equal(ExpectedIds, ids);
    }

    [Fact]
    public void Validate_flags_unknown_and_superseded_citations()
    {
        var dir = Path.Combine(Path.GetTempPath(), $"sgt-adr-{Guid.NewGuid():N}");
        Directory.CreateDirectory(dir);
        try
        {
            File.WriteAllText(Path.Combine(dir, "ADR-0001.md"), "---\nid: ADR-0001\nstatus: accepted\n---\n");
            File.WriteAllText(Path.Combine(dir, "ADR-0002.md"), "---\nid: ADR-0002\nstatus: superseded\n---\n");

            var findings = AdrGate.ValidateAgainstAdrDir("see ADR-0001, ADR-0002, ADR-9999", dir);
            Assert.Contains(findings, f => f.Contains("ADR-0002") && f.Contains("superseded"));
            Assert.Contains(findings, f => f.Contains("ADR-9999") && f.Contains("not found"));
            Assert.DoesNotContain(findings, f => f.Contains("ADR-0001"));
        }
        finally
        {
            Directory.Delete(dir, recursive: true);
        }
    }
}