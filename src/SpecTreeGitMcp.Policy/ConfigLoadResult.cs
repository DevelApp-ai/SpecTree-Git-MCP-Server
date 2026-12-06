namespace SpecTreeGitMcp.Policy;

public sealed class ConfigLoadResult
{
    public ConfigLoadResult(ServerConfig config, bool valid, IReadOnlyList<string> findings)
    {
        Config = config;
        Valid = valid;
        Findings = findings;
    }

    public ServerConfig Config { get; }

    public bool Valid { get; }

    public IReadOnlyList<string> Findings { get; }
}