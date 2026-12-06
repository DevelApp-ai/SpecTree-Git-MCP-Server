using System.Text.Json;

using SpecTreeGitMcp.Policy;

namespace SpecTreeGitMcp.Cli;

internal sealed class Program
{
    private static int Main(string[] args)
    {
        if (args.Length == 0 || args[0] == "--help")
        {
            Console.Out.Write("spectree-git-mcp: --mcp [config] | doctor --selftest | validate-config [path]");
            return 0;
        }

        return args[0] switch
        {
            "doctor" => Doctor(),
            "validate-config" => ValidateConfig(args.Length > 1 ? args[1] : null),
            _ => NotImplemented(),
        };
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
        Console.Error.Write("not implemented yet (M1: config/policy/audit only)");
        return 2;
    }
}