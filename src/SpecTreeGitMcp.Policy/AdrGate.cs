using System.Text.RegularExpressions;

namespace SpecTreeGitMcp.Policy;

/// <summary>
/// ADR citation gate, mirroring the gate.rego semantics of the
/// deterministic-technical-design-specification repo: PR bodies touching governed
/// paths must cite a governing ADR-####; unknown or superseded citations are findings.
/// </summary>
public static class AdrGate
{
    private static readonly Regex CitationPattern = new(@"ADR-\d{4}", RegexOptions.Compiled);

    private static readonly Regex IdPattern = new(@"^id:\s*(ADR-\d{4})\s*$", RegexOptions.Compiled | RegexOptions.Multiline);

    private static readonly Regex StatusPattern = new(@"^status:\s*(\w+)\s*$", RegexOptions.Compiled | RegexOptions.Multiline);

    public static IReadOnlyList<string> FindCitations(string text)
    {
        ArgumentNullException.ThrowIfNull(text);
        var matches = CitationPattern.Matches(text);
        var ids = new List<string>();
        foreach (Match match in matches)
        {
            if (!ids.Contains(match.Value, StringComparer.Ordinal))
            {
                ids.Add(match.Value);
            }
        }

        return ids;
    }

    public static List<string> ValidateAgainstAdrDir(string text, string adrDir)
    {
        ArgumentNullException.ThrowIfNull(text);
        ArgumentException.ThrowIfNullOrWhiteSpace(adrDir);
        var findings = new List<string>();
        if (!Directory.Exists(adrDir))
        {
            findings.Add($"adr directory not found: {adrDir}");
            return findings;
        }

        var known = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var file in Directory.EnumerateFiles(adrDir, "*.md"))
        {
            var head = File.ReadAllText(file);
            var idMatch = IdPattern.Match(head);
            if (!idMatch.Success)
            {
                continue;
            }

            var statusMatch = StatusPattern.Match(head);
            known[idMatch.Groups[1].Value] = statusMatch.Success ? statusMatch.Groups[1].Value : "unknown";
        }

        foreach (var citation in FindCitations(text))
        {
            if (!known.TryGetValue(citation, out var status))
            {
                findings.Add($"{citation}: cited ADR not found in {adrDir}");
            }
            else if (string.Equals(status, "superseded", StringComparison.OrdinalIgnoreCase))
            {
                findings.Add($"{citation}: cited ADR is superseded");
            }
        }

        return findings;
    }
}