using Xunit;

namespace SpecTreeGitMcp.Tests;

public sealed class SkeletonTests
{
    [Fact]
    public void Skeleton_assembles()
    {
        Assert.NotNull(typeof(SpecTreeGitMcp.Domain.DomainMarker));
    }
}