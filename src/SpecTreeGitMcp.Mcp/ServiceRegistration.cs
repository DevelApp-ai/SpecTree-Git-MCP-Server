using Microsoft.Extensions.DependencyInjection;

using SpecTreeGitMcp.Audit;
using SpecTreeGitMcp.Domain;
using SpecTreeGitMcp.Git;
using SpecTreeGitMcp.Policy;
using SpecTreeGitMcp.Providers;

namespace SpecTreeGitMcp.Mcp;

/// <summary>
/// DI wiring for the MCP server: config, git process, policy engine, audit log,
/// git provider (GitHub), tool services. Deny-by-default: an invalid config yields
/// an empty RepoScope and a PolicyEngine that denies everything.
/// </summary>
public static class ServiceRegistration
{
    public const string ActorEnvVar = "SPECTREE_GIT_ACTOR";

    public static string DefaultActor() =>
        Environment.GetEnvironmentVariable(ActorEnvVar) is { Length: > 0 } actor ? actor : "agent";

    public static IServiceCollection AddSpecTreeGitMcp(this IServiceCollection services, string? configPath)
    {
        var load = ConfigLoader.Load(configPath);
        var config = load.Config;
        services.AddSingleton(load);
        services.AddSingleton(config);
        services.AddSingleton(config.Audit);
        services.AddSingleton(config.Git);
        services.AddSingleton(_ => new GitProcess(config.Git.Exe, config.Git.TimeoutSeconds, config.Git.MaxOutputBytes));
        services.AddSingleton(_ => new RepoScope(config.RepoRoots.Select(ToRepoRoot)));
        services.AddSingleton<GitOperations>();
        services.AddSingleton(_ => new PolicyEngine(load));
        services.AddSingleton(_ => new AuditLog(config.Audit.Path));
        services.AddSingleton(_ => new HttpClient());
        services.AddSingleton<IGitProvider>(sp => new GitHubProvider(
            sp.GetRequiredService<HttpClient>(),
            sp.GetRequiredService<GitOperations>(),
            string.IsNullOrWhiteSpace(config.Provider.ApiBase) ? GitHubProvider.DefaultApiBase : config.Provider.ApiBase,
            string.IsNullOrWhiteSpace(config.Provider.TokenEnvVar) ? GitHubProvider.DefaultTokenEnvVar : config.Provider.TokenEnvVar));
        services.AddSingleton(sp => new ProviderToolService(
            sp.GetRequiredService<GitOperations>(),
            sp.GetRequiredService<IGitProvider>(),
            sp.GetRequiredService<PolicyEngine>(),
            sp.GetRequiredService<AuditLog>(),
            DefaultActor()));
        services.AddSingleton(sp => new GitToolService(
            sp.GetRequiredService<GitOperations>(),
            sp.GetRequiredService<PolicyEngine>(),
            sp.GetRequiredService<AuditLog>(),
            DefaultActor()));
        services.AddSingleton<GitReadTools>();
        services.AddSingleton<GitWriteTools>();
        services.AddSingleton(_ => new MetaTools(_.GetRequiredService<GitProcess>(), configPath, config.Audit));
        services.AddSingleton<SpecTreeTools>();
        services.AddSingleton<ProviderTools>();
        services.AddSingleton<OnboardPrService>();
        services.AddSingleton<OnboardPrTools>();
        return services;
    }

    private static RepoRoot ToRepoRoot(RepoRootConfig root) =>
        new(root.Path, root.Alias is { Length: > 0 } alias ? alias : new DirectoryInfo(root.Path).Name);
}