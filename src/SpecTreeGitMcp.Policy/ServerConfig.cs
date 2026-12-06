namespace SpecTreeGitMcp.Policy;

public sealed class ServerConfig
{
    public List<RepoRootConfig> RepoRoots { get; set; } = new();

    public Dictionary<string, ActorConfig> Actors { get; set; } = new(StringComparer.Ordinal);

    public AuditConfig Audit { get; set; } = new();

    public GitConfig Git { get; set; } = new();

    public ProviderConfig Provider { get; set; } = new();
}

public sealed class RepoRootConfig
{
    public string Path { get; set; } = string.Empty;

    public string? Alias { get; set; }
}

public sealed class ActorConfig
{
    public List<string> AllowedCommands { get; set; } = new();

    public List<string> ProtectedBranches { get; set; } = new();

    public bool DenyPushToProtected { get; set; }

    public string? CommitMessagePattern { get; set; }

    public bool RequireAdrCitationInPrBody { get; set; }
}

public sealed class AuditConfig
{
    public string Path { get; set; } = "audit.jsonl";

    public long MaxBytes { get; set; } = 10 * 1024 * 1024;
}

public sealed class GitConfig
{
    public string Exe { get; set; } = "git";

    public int TimeoutSeconds { get; set; } = 30;

    public int MaxOutputBytes { get; set; } = 1024 * 1024;
}
public sealed class ProviderConfig
{
    public string Kind { get; set; } = "github";

    public string ApiBase { get; set; } = "https://api.github.com";

    public string TokenEnvVar { get; set; } = "GITHUB_TOKEN";
}