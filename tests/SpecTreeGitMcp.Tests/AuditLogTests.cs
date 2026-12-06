using SpecTreeGitMcp.Audit;

using SpecTreeGitMcp.Domain;

using Xunit;

namespace SpecTreeGitMcp.Tests;

public sealed class AuditLogTests
{
    [Fact]
    public void Append_writes_one_jsonl_line()
    {
        var path = Path.Combine(Path.GetTempPath(), $"sgt-audit-{Guid.NewGuid():N}.jsonl");
        try
        {
            using (var log = new AuditLog(path))
            {
                log.Append(new AuditEntry(DateTimeOffset.UtcNow, "agent", "git_status", "repo", "status", "abc123", "allowed", 0, 12));
            }

            var lines = File.ReadAllLines(path);
            Assert.Single(lines);
            Assert.Contains("\"actor\":\"agent\"", lines[0]);
            Assert.Contains("\"decision\":\"allowed\"", lines[0]);
        }
        finally
        {
            if (File.Exists(path))
            {
                File.Delete(path);
            }
        }
    }
}