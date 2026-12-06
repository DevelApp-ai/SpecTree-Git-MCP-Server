using NetArchTest.Rules;

using Xunit;

namespace SpecTreeGitMcp.ArchitectureTests;

public sealed class LayeringTests
{
    [Fact]
    public void Domain_should_not_depend_on_mcp()
    {
        var result = Types
            .InAssembly(typeof(SpecTreeGitMcp.Domain.DomainMarker).Assembly)
            .ShouldNot()
            .HaveDependencyOn("SpecTreeGitMcp.Mcp")
            .GetResult();

        Assert.True(result.IsSuccessful);
    }

    [Fact]
    public void Git_should_not_depend_on_mcp()
    {
        var result = Types
            .InAssembly(typeof(SpecTreeGitMcp.Git.GitOperations).Assembly)
            .ShouldNot()
            .HaveDependencyOn("SpecTreeGitMcp.Mcp")
            .GetResult();

        Assert.True(result.IsSuccessful);
    }

    [Fact]
    public void Policy_should_not_depend_on_mcp()
    {
        var result = Types
            .InAssembly(typeof(SpecTreeGitMcp.Policy.PolicyEngine).Assembly)
            .ShouldNot()
            .HaveDependencyOn("SpecTreeGitMcp.Mcp")
            .GetResult();

        Assert.True(result.IsSuccessful);
    }

    [Fact]
    public void Audit_should_not_depend_on_mcp()
    {
        var result = Types
            .InAssembly(typeof(SpecTreeGitMcp.Audit.AuditLog).Assembly)
            .ShouldNot()
            .HaveDependencyOn("SpecTreeGitMcp.Mcp")
            .GetResult();

        Assert.True(result.IsSuccessful);
    }
}