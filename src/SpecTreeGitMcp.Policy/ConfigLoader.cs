using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;

using JsonSchema.Net;
using JsonSchema.Net.Evaluation;

namespace SpecTreeGitMcp.Policy;

public static class ConfigLoader
{
    public const string ConfigFileName = "spec-tree-git.config.json";

    public const string ConfigEnvVar = "SPECTREE_GIT_CONFIG";

    private const string EmbeddedSchemaName = "SpecTreeGitMcp.Policy.spec-tree-git.config.schema.json";

    private static readonly JsonSerializerOptions SerializerOptions = new()
    {
        PropertyNameCaseInsensitive = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase
    };

    public static string? ResolvePath(string? explicitPath)
    {
        if (!string.IsNullOrWhiteSpace(explicitPath))
        {
            return Path.GetFullPath(explicitPath);
        }

        var env = Environment.GetEnvironmentVariable(ConfigEnvVar);
        if (!string.IsNullOrWhiteSpace(env))
        {
            return Path.GetFullPath(env);
        }

        var cwd = Path.Combine(Directory.GetCurrentDirectory(), ConfigFileName);
        if (File.Exists(cwd))
        {
            return cwd;
        }

        var beside = Path.Combine(AppContext.BaseDirectory, ConfigFileName);
        return File.Exists(beside) ? beside : null;
    }

    public static ConfigLoadResult Load(string? explicitPath)
    {
        var findings = new List<string>();
        var path = ResolvePath(explicitPath);
        if (path is null || !File.Exists(path))
        {
            findings.Add("config file not found");
            return DenyAll(findings);
        }

        try
        {
            var node = JsonNode.Parse(File.ReadAllText(path));
            if (node is null)
            {
                findings.Add("config is empty");
                return DenyAll(findings);
            }

            var schema = LoadSchema();
            var results = schema.Evaluate(node, new EvaluationOptions { OutputFormat = OutputFormat.List });
            CollectErrors(results, findings);

            var config = node.Deserialize<ServerConfig>(SerializerOptions);
            if (config is null)
            {
                findings.Add("config could not be deserialized");
                return DenyAll(findings);
            }

            findings.AddRange(SemanticValidate(config));
            return findings.Count > 0 ? DenyAll(findings) : new ConfigLoadResult(config, true, findings);
        }
        catch (Exception ex) when (ex is JsonException or IOException or ArgumentException)
        {
            findings.Add($"config load failed: {ex.Message}");
            return DenyAll(findings);
        }
    }

    public static ConfigLoadResult DenyAll(IReadOnlyList<string> findings) =>
        new(new ServerConfig(), false, findings);

    private static JsonSchema LoadSchema()
    {
        var assembly = typeof(ConfigLoader).Assembly;
        using var stream = assembly.GetManifestResourceStream(EmbeddedSchemaName)
            ?? throw new InvalidOperationException("embedded config schema is missing");
        using var reader = new StreamReader(stream);
        return JsonSchema.FromText(reader.ReadToEnd());
    }

    private static void CollectErrors(EvaluationResult result, List<string> findings)
    {
        if (!result.IsValid && result.Errors is { Count: > 0 } errors)
        {
            foreach (var pair in errors)
            {
                findings.Add($"{result.InstanceLocation}: {pair.Key}: {pair.Value}");
            }
        }

        foreach (var detail in result.Details)
        {
            CollectErrors(detail, findings);
        }
    }

    private static IEnumerable<string> SemanticValidate(ServerConfig config)
    {
        var findings = new List<string>();
        foreach (var root in config.RepoRoots)
        {
            if (!Directory.Exists(root.Path))
            {
                findings.Add($"repoRoot does not exist: {root.Path}");
            }
        }

        foreach (var pair in config.Actors)
        {
            var actor = pair.Key;
            var actorConfig = pair.Value;
            foreach (var command in actorConfig.AllowedCommands)
            {
                if (command != "*" && !PolicyEngine.Vocabulary.Contains(command))
                {
                    findings.Add($"actor {actor}: unknown command '{command}'");
                }
            }

            if (actorConfig.CommitMessagePattern is { } pattern)
            {
                try
                {
                    _ = new Regex(pattern, RegexOptions.None, TimeSpan.FromSeconds(1));
                }
                catch (ArgumentException)
                {
                    findings.Add($"actor {actor}: invalid commitMessagePattern");
                }
            }
        }

        return findings;
    }
}