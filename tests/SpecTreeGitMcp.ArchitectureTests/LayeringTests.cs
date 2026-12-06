using NetArchTest.Roslyn;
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
            .HaveDependencyOn("SpecTreeGitMcp.Mcp");

        Assert.True(result.IsSuccessful, result.FailureMessage);
    }
}