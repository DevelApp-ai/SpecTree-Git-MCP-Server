using System.Text.Json;

using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

using ModelContextProtocol;

using SpecTreeGitMcp.Git;
using SpecTreeGitMcp.Mcp;
using SpecTreeGitMcp.Policy;

namespace SpecTreeGitMcp.Cli;

internal sealed class Program
{
    private static readonly string[] GitVersionArgs = ["--version"];

    private static readonly JsonSerializerOptions JsonOptions = new();

    private static async Task<int> Main(string[] args)
    {
        if (args.Length == 0 || args[0] == "--help")
        {
            Console.Out.Write("spectree-git-mcp: --mcp [config] | doctor [--selftest] [config] | validate-config [path]");
            return 0;
        }

        return args[0] switch
        {
            "--mcp" => await RunMcpAsync(args.Length > 1 ? args[1] : null).ConfigureAwait(false),
            "doctor" => await DoctorAsync(args.Length > 2 ? args[2] : null).ConfigureAwait(false),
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
            .AddMcpServer(options => options.ServerInfo = new() { Name = "spectree-git-mcp", Version = "0.6.0" })
            .WithStdioServerTransport()
            .WithToolsFromAssembly(typeof(GitReadTools).Assembly);
        await builder.Build().RunAsync().ConfigureAwait(false);
        return 0;
    }

    private static async Task<int> DoctorAsync(string? configPath)
    {
        var checks = new Dictionary<string, object?>(StringComparer.Ordinal);

        var proc = new GitProcess("git", 30, 1024 * 1024);
        var git = await proc.RunAsync(Directory.GetCurrentDirectory(), GitVersionArgs).ConfigureAwait(false);
        checks["git"] = new { ok = git.Success, version = git.StdOut.Trim(), stderr = git.StdErr };

        var schemaNames = typeof(PolicyEngine).Assembly.GetManifestResourceNames();
        var schemaOk = schemaNames.Any(n => n.EndsWith("spec-tree-git.config.schema.json", StringComparison.Ordinal));
        checks["schema"] = new { ok = schemaOk };

        var configPathResolved = ConfigLoader.ResolvePath(configPath);
        bool configOk;
        if (configPathResolved is null)
        {
            configOk = true;
            checks["config"] = new { ok = true, skipped = true, reason = "no config file found (SPECTREE_GIT_CONFIG unset, none in cwd)" };
        }
        else
        {
            var load = ConfigLoader.Load(configPathResolved);
            configOk = load.Valid;
            checks["config"] = new { ok = load.Valid, path = configPathResolved, findings = load.Findings };
        }

        var auditOk = true;
        var auditDetail = "skipped (no config)";
        if (configPathResolved is not null)
        {
            var load = ConfigLoader.Load(configPathResolved);
            var auditDir = Path.GetDirectoryName(Path.GetFullPath(load.Config.Audit.Path));
            try
            {
                Directory.CreateDirectory(auditDir ?? ".");
                var probe = Path.Combine(auditDir ?? ".", $".sgt-probe-{Guid.NewGuid():N}");
                await File.WriteAllTextAsync(probe, "x").ConfigureAwait(false);
                File.Delete(probe);
                auditDetail = load.Config.Audit.Path;
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                auditOk = false;
                auditDetail = ex.Message;
            }
        }

        checks["audit"] = new { ok = auditOk, path = auditDetail };
        checks["spectree"] = new { ok = true, assembly = typeof(SpecTreeGitMcp.SpecTree.SpecTreeService).Assembly.GetName().Name };
        checks["mcp"] = new { ok = true, sdk = typeof(GitReadTools).Assembly.GetName().Version?.ToString() };

        var ok = git.Success && schemaOk && configOk && auditOk;
        var payload = JsonSerializer.Serialize(new { status = ok ? "ok" : "fail", checks }, JsonOptions);
        Console.Out.Write(payload);
        return ok ? 0 : 1;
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