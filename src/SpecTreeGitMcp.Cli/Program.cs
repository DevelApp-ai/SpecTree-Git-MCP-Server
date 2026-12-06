using System.Text.Json;

using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

using ModelContextProtocol;

using SpecTreeGitMcp.Mcp;
using SpecTreeGitMcp.Policy;

namespace SpecTreeGitMcp.Cli;

internal sealed class Program
{
    private static async Task<int> Main(string[] args)
    {
        if (args.Length == 0 || args[0] == "--help")
        {
            Console.Out.Write("spectree-git-mcp: --mcp [config] | doctor --selftest | validate-config [path]");
            return 0;
        }

        return args[0] switch
        {
            "--mcp" => await RunMcpAsync(args.Length > 1 ? args[1] : null).ConfigureAwait(false),
            "doctor" => Doctor(),
            "validate-config" => ValidateConfig(args.Length > 1 ? args[1] : null),
            _ => NotImplemented(),
        };
    }

    private static async Task<int> RunMcpAsync(string? configPath)
    {
        var builder = Host.CreateApplicationBuilder();
        builder.Logging.AddConsole(options => options.LogToStandardErrorThreshold = LogLevel.Trace);
        builder.Services.AddSpecTreeGitMcp(configPath);
        builder.Services
            .AddMcpServer(options => options.ServerInfo = new() { Name = "spectree-git-mcp", Version = "0.4.0" })
            .WithStdioServerTransport()
            .WithToolsFromAssembly(typeof(GitReadTools).Assembly);
        await builder.Build().RunAsync().ConfigureAwait(false);
        return 0;
    }

    private static int Doctor()
    {
        Console.Out.Write("{\"status\":\"ok\",\"checks\":{\"skeleton\":true}}");
        return 0;
    }

    private static int ValidateConfig(string? path)
    {
        var result = ConfigLoader.Load(path);
        Console.Out.Write(JsonSerializer.Serialize(new { valid = result.Valid, findings = result.Findings }));
        return result.Valid ? 0 : 1;
    }

    private static int NotImplemented()
    {
        Console.Error.Write("unknown command; expected --mcp, doctor, validate-config");
        return 2;
    }
}