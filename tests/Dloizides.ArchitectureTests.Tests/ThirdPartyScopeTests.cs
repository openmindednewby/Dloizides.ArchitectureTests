using System;
using Dirty.Web;
using Xunit;

namespace Dloizides.ArchitectureTests.Tests;

public sealed class ThirdPartyScopeTests
{
    [Fact]
    public void ThirdPartyViolations_WithMassTransitScopedToInfrastructure_ReportsTheApplicationType()
    {
        var service = ServiceArchitecture.Load(typeof(DirtyWebMarker).Assembly);
        ThirdPartyScope[] scopes = [new("MassTransit*", [ServiceLayer.Infrastructure])];

        var violations = service.ThirdPartyViolations(scopes);

        Assert.Contains(violations, violation => violation.StartsWith("Dirty.Application.OrderPublisher uses MassTransit.IBus", StringComparison.Ordinal));
    }

    [Fact]
    public void ThirdPartyViolations_WithMassTransitScopedToInfrastructure_SkipsTheInfrastructureType()
    {
        var service = ServiceArchitecture.Load(typeof(DirtyWebMarker).Assembly);
        ThirdPartyScope[] scopes = [new("MassTransit*", [ServiceLayer.Infrastructure])];

        var violations = service.ThirdPartyViolations(scopes);

        Assert.DoesNotContain(violations, violation => violation.StartsWith("Dirty.Infrastructure.BusPublisher", StringComparison.Ordinal));
    }

    [Fact]
    public void ThirdPartyViolations_WithoutScopes_ReportsNothing()
    {
        var service = ServiceArchitecture.Load(typeof(DirtyWebMarker).Assembly);

        var violations = service.ThirdPartyViolations([]);

        Assert.Empty(violations);
    }

    [Fact]
    public void FromAllowlist_WithScopedAndUnscopedEntries_ReadsOnlyTheScopedOne()
    {
        const string json = """{ "nuget": { "MassTransit*": { "class": "C", "scope": ["Infrastructure"] }, "Shouldly": { "class": "B" } }, "npm": {} }""";

        var scopes = ThirdPartyScope.FromAllowlist(json);

        var scope = Assert.Single(scopes);
        Assert.Equal("MassTransit*", scope.Package);
        Assert.Equal([ServiceLayer.Infrastructure], scope.Layers);
    }

    [Theory]
    [InlineData("Persistence")]
    [InlineData("1")]
    public void FromAllowlist_WithUnknownLayer_ThrowsFormatException(string layer)
    {
        var json = "{ \"nuget\": { \"MassTransit*\": { \"class\": \"C\", \"scope\": [\"" + layer + "\"] } } }";

        var parse = () => ThirdPartyScope.FromAllowlist(json);

        Assert.Throws<FormatException>(parse);
    }

    [Theory]
    [InlineData("Shouldly", "Shouldly.ShouldBeTestExtensions", true)]
    [InlineData("Shouldly", "ShouldlyExtra.Thing", false)]
    [InlineData("Ardalis.*", "Ardalis.Result.Result", true)]
    public void Matches_WithExactOrPrefixKey_MatchesOnlyThePackageNamespace(string package, string typeFullName, bool expected)
    {
        var scope = new ThirdPartyScope(package, [ServiceLayer.Infrastructure]);

        var matches = scope.Matches(typeFullName);

        Assert.Equal(expected, matches);
    }
}
