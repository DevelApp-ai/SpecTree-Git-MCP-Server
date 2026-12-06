using System.ComponentModel;
using System.Text.Json;

using ModelContextProtocol.Server;

using SpecTreeGitMcp.Git;
using SpecTreeGitMcp.Policy;

namespace SpecTreeGitMcp.Mcp;

/// <summary>
/// Server meta tools: server_doctor, policy_validate, audit_tail.
/// Results are JSON documents in content[0].text.
/// </summary>
[McpServerToolType]
public sealed class MetaTools
{
    private static readonly JsonSerializerOptions JsonOptions = new() { PropertyNamingPolicy = JsonNamingPolicy.CamelCase };

    private static readonly string[] GitVersionArgs = ["--version"];

    private readonly GitProcess _git;
    private readonly string? _configPath;
    private readonly AuditConfig _audit;

    public MetaTools(GitProcess git, string? configPath, AuditConfig audit)
    {
        ArgumentNullException.ThrowIfNull(git);
        ArgumentNullException.ThrowIfNull(audit);
        _git = git;
        _configPath = configPath;
        _audit = audit;
    }

    [McpServerTool(Name = "server_doctor")]
    [Description("Self-test: git executable, config validity, audit path. Diagnostic only.")]
    public async Task<string> DoctorAsync(CancellationToken cancellationToken = default)
    {
        var version = await _git.RunAsync(Directory.GetCurrentDirectory(), GitVersionArgs, cancellationToken).ConfigureAwait(false);
        var load = ConfigLoader.Load(_configPath);
        return JsonSerializer.Serialize(
            new
            {
                ok = version.Success && load.Valid,
                checks = new
                {
                    git = new { ok = version.Success, version = version.StdOut.Trim(), stderr = version.StdErr },
                    config = new { ok = load.Valid, findings = load.Findings },
                    auditPath = _audit.Path
                }
            },
            JsonOptions);
    }

    [McpServerTool(Name = "policy_validate")]
    [Description("Re-validate the server config against the embedded JSON Schema and semantic rules.")]
    public string PolicyValidate()
    {
        var load = ConfigLoader.Load(_configPath);
        return JsonSerializer.Serialize(new { ok = load.Valid, findings = load.Findings }, JsonOptions);
    }

    [McpServerTool(Name = "audit_tail")]
    [Description("Return the last n audit entries (default 20) as JSON lines.")]
    public string AuditTail(int n = 20)
    {
        if (n < 0)
        {
            n = 0;
        }

        var path = _audit.Path;
        if (!File.Exists(path))
        {
            return JsonSerializer.Serialize(new { ok = true, count = 0, lines = Array.Empty<string>() }, JsonOptions);
        }

        var all = ReadAllLinesShared(path);
        var lines = all.Count > n ? all.GetRange(all.Count - n, n) : all;
        return JsonSerializer.Serialize(new { ok = true, count = lines.Count, lines }, JsonOptions);
    }

    private static List<string> ReadAllLinesShared(string path)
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
}