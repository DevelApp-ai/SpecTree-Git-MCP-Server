using System.ComponentModel;
using System.Diagnostics.CodeAnalysis;

using ModelContextProtocol.Server;

namespace SpecTreeGitMcp.Mcp;

/// <summary>
/// SpecTree onboarding/guardrail tools. The surface is registered now;
/// the real implementation lands in milestone M5 (project refs to SpecTreeGenerator).
/// </summary>
[McpServerToolType]
[SuppressMessage("Performance", "CA1822:Mark members as static", Justification = "MCP SDK invokes tool methods on a DI-created instance")]
public sealed class SpecTreeTools
{
    private const string NotReady = "{\"ok\":false,\"error\":\"spectree integration lands in milestone M5\"}";

    [McpServerTool(Name = "spectree_onboard")]
    [Description("Generate a SpecTree onboarding tree for a repo alias. Implemented in M5.")]
    public string Onboard(string repo)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(repo);
        return NotReady;
    }

    [McpServerTool(Name = "spectree_check")]
    [Description("Validate a SpecTree tree against budgets and policy guardrails. Implemented in M5.")]
    public string Check(string treePath)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(treePath);
        return NotReady;
    }

    [McpServerTool(Name = "spectree_status")]
    [Description("Report SpecTree guardrail status for a tree. Implemented in M5.")]
    public string Status(string treePath)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(treePath);
        return NotReady;
    }
}