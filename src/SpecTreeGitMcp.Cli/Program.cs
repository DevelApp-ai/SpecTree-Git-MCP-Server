namespace SpecTreeGitMcp.Cli;

internal sealed class Program
{
    private static int Main(string[] args)
    {
        if (args.Length == 0 || args[0] == "--help")
        {
            Console.Out.Write("spectree-git-mcp: --mcp [config] | doctor --selftest | validate-config <path>");
            return 0;
        }

        return args[0] switch
        {
            "doctor" => Doctor(),
            _ => NotImplemented(),
        };
    }

    private static int Doctor()
    {
        Console.Out.Write("{\"status\":\"ok\",\"checks\":{\"skeleton\":true}}");
        return 0;
    }

    private static int NotImplemented()
    {
        Console.Error.Write("not implemented yet (M0 skeleton)");
        return 2;
    }
}