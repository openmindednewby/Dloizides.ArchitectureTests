using System;
using Clean.Web;
using Leaky.Web;
using Shop.API;
using Thin.API;
using Xunit;

namespace Dloizides.ArchitectureTests.Tests;

public sealed class CleanLayoutRulesTests
{
    [Fact]
    public void MissingLayers_WithCoreAndApiOnly_ReportsApplicationAndInfrastructure()
    {
        var service = ServiceArchitecture.Load(typeof(ThinApiMarker).Assembly);

        var missing = service.MissingLayers();

        Assert.Equal([ServiceLayer.Application, ServiceLayer.Infrastructure], missing);
    }

    [Theory]
    [InlineData(typeof(CleanWebMarker))]
    [InlineData(typeof(ShopApiMarker))]
    public void MissingLayers_WithAllFourLayersUnderAnyAlias_ReportsNothing(Type webMarker)
    {
        var service = ServiceArchitecture.Load(webMarker.Assembly);

        var missing = service.MissingLayers();

        Assert.Empty(missing);
    }

    [Fact]
    public void WebInfrastructureViolations_WithPlantedEndpointUsingDbContext_ReportsTheEndpoint()
    {
        var service = ServiceArchitecture.Load(typeof(LeakyWebMarker).Assembly);

        var violations = service.WebInfrastructureViolations();

        Assert.Contains(violations, violation => violation.Contains("Leaky.Web.OrdersEndpoint", StringComparison.Ordinal));
    }

    [Theory]
    [InlineData("Leaky.Web.Program")]
    [InlineData("Leaky.Web.LeakyServiceCollectionExtensions")]
    public void WebInfrastructureViolations_WithCompositionRootUsingDbContext_SkipsTheRoot(string rootType)
    {
        var service = ServiceArchitecture.Load(typeof(LeakyWebMarker).Assembly);

        var violations = service.WebInfrastructureViolations();

        Assert.DoesNotContain(violations, violation => violation.Contains(rootType, StringComparison.Ordinal));
    }

    [Theory]
    [InlineData(typeof(CleanWebMarker))]
    [InlineData(typeof(ShopApiMarker))]
    public void WebInfrastructureViolations_WithInfrastructureOnlyInCompositionRoot_ReportsNothing(Type webMarker)
    {
        var service = ServiceArchitecture.Load(webMarker.Assembly);

        var violations = service.WebInfrastructureViolations();

        Assert.Empty(violations);
    }

    [Theory]
    [InlineData("Leaky.Infrastructure.AutoMapperProfile")]
    [InlineData("Leaky.Infrastructure.MapsterMapping")]
    [InlineData("Leaky.Infrastructure.ExpressMapping")]
    [InlineData("Leaky.Infrastructure.TinyMapping")]
    public void ReflectionMapperViolations_WithPlantedMapperUse_ReportsTheType(string offendingType)
    {
        var service = ServiceArchitecture.Load(typeof(LeakyWebMarker).Assembly);

        var violations = service.ReflectionMapperViolations();

        Assert.Contains(violations, violation => violation.StartsWith(offendingType + " uses", StringComparison.Ordinal));
    }

    [Theory]
    [InlineData(typeof(CleanWebMarker))]
    [InlineData(typeof(ShopApiMarker))]
    public void ReflectionMapperViolations_WithHandMappingOrMapperly_ReportsNothing(Type webMarker)
    {
        var service = ServiceArchitecture.Load(webMarker.Assembly);

        var violations = service.ReflectionMapperViolations();

        Assert.Empty(violations);
    }
}
