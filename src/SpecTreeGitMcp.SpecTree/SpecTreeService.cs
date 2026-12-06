using System.Text.Json;

using SpecTreeGenerator.Cli.Guardrails;
using SpecTreeGenerator.Pipeline;

namespace SpecTreeGitMcp.SpecTree;

public sealed record SpecTreeCheckResult(string TreePath, bool Ok, IReadOnlyList<string> Violations);

public sealed record SpecTreeStatusResult(string TreePath, bool Ok, int NodeCount, int MaxDepth, bool HasPolicy, IReadOnlyList<string> Violations);

public sealed record SpecTreeOnboardResult(bool DryRun, string SourceDirectory, string OutputDirectory, string? SpecTreeJsonPath, int OutputFileCount, bool Converged, int Generations);

/// <summary>
/// Thin adapter over DevelApp-ai/SpecTreeGenerator (pinned under external/):
/// spectree check/status reuse SpecTreeCheck + SpecTreeValidator guardrails,
/// onboard runs the OptimizationPipeline in-process.
/// </summary>
public static class SpecTreeService
{
    private static readonly JsonSerializerOptions JsonOptions = new() { PropertyNameCaseInsensitive = true };

    public static Task<SpecTreeCheckResult> CheckAsync(string treePath, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(treePath);
        var violations = SpecTreeCheck.Run(treePath);
        return Task.FromResult(new SpecTreeCheckResult(treePath, violations.Count == 0, violations));
    }

    public static async Task<SpecTreeStatusResult> StatusAsync(string treePath, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(treePath);
        var check = await CheckAsync(treePath, cancellationToken).ConfigureAwait(false);
        var jsonPath = Path.Combine(treePath, SpecTreeJsonWriter.DefaultFileName);
        if (!File.Exists(jsonPath))
        {
            return new SpecTreeStatusResult(treePath, false, 0, 0, false, check.Violations);
        }

        var document = JsonSerializer.Deserialize<SpecTreeDocumentDto>(
            await File.ReadAllTextAsync(jsonPath, cancellationToken).ConfigureAwait(false), JsonOptions);
        if (document is null)
        {
            return new SpecTreeStatusResult(treePath, false, 0, 0, false, check.Violations);
        }

        var (nodeCount, maxDepth) = Measure(document.Roots, 0);
        var policy = document.HierarchyPolicy;
        var hasPolicy = policy is not null && (policy.MaxDepth.HasValue || policy.NodeBudgetChars.HasValue || policy.TotalPromptBudgetChars.HasValue || policy.MaxConditionalDepth.HasValue);
        return new SpecTreeStatusResult(treePath, check.Ok, nodeCount, maxDepth, hasPolicy, check.Violations);
    }

    public static async Task<SpecTreeOnboardResult> OnboardAsync(string sourceDirectory, string outputDirectory, bool dryRun, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(sourceDirectory);
        ArgumentException.ThrowIfNullOrWhiteSpace(outputDirectory);
        if (dryRun)
        {
            return new SpecTreeOnboardResult(true, sourceDirectory, outputDirectory, null, 0, false, 0);
        }

        var config = new OptimizationPipelineConfig
        {
            SourceCodeDirectory = sourceDirectory,
            OutputDirectory = outputDirectory,
            MistralApiKey = Environment.GetEnvironmentVariable("MISTRAL_API_KEY") ?? string.Empty
        };
        var result = await new OptimizationPipeline().RunAsync(config).ConfigureAwait(false);
        return new SpecTreeOnboardResult(false, sourceDirectory, outputDirectory, result.SpecTreeJsonPath, result.OutputFilePaths.Count, result.Converged, result.Generations);
    }

    private static (int NodeCount, int MaxDepth) Measure(IReadOnlyList<SpecTreeNodeDto> nodes, int depth)
    {
        var count = 0;
        var max = 0;
        foreach (var node in nodes)
        {
            count++;
            var child = Measure(node.Children, depth + 1);
            count += child.NodeCount;
            max = Math.Max(max, Math.Max(depth, child.MaxDepth));
        }

        return (count, max);
    }
}