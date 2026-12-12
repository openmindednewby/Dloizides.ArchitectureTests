using System;
using System.Collections.Generic;
using System.Linq;
using Xunit;

namespace Dloizides.ArchitectureTests;

/// <summary>The house architecture rules; derive one test class per service.</summary>
public abstract class HouseRules<TWebMarker>
{
    private static readonly Lazy<ServiceArchitecture> Service = new(() => ServiceArchitecture.Load(typeof(TWebMarker).Assembly));

    [Fact]
    public void Layout_WhenLayersChecked_HasAllFourLayers() => AssertNoNewFinding(HouseRuleNames.Layout);

    [Fact]
    public void DomainLayer_WhenDependenciesChecked_UsesNoOuterLayer() => AssertNoNewFinding(HouseRuleNames.DomainLayer);

    [Fact]
    public void ApplicationLayer_WhenDependenciesChecked_UsesOnlyDomain() => AssertNoNewFinding(HouseRuleNames.ApplicationLayer);

    [Fact]
    public void InfrastructureLayer_WhenDependenciesChecked_DoesNotUseWeb() => AssertNoNewFinding(HouseRuleNames.InfrastructureLayer);

    [Fact]
    public void WebLayer_WhenDependenciesChecked_UsesInfrastructureOnlyInCompositionRoot() => AssertNoNewFinding(HouseRuleNames.WebLayer);

    [Fact]
    public void AllLayers_WhenMappingChecked_UseNoReflectionMapper() => AssertNoNewFinding(HouseRuleNames.ReflectionMapper);

    [Fact]
    public void Requests_WhenValidatorsChecked_EachHasAValidator() => AssertNoNewFinding(HouseRuleNames.RequestValidator);

    [Fact]
    public void RequestValidatorExemptions_WhenValidatorsChecked_EachStillLacksAValidator() => Assert.Empty(ExemptionFilter.Stale(MissingValidators(), RequestValidatorExemptions));

    [Fact]
    public void ThirdParty_WhenScopesChecked_IsUsedOnlyInItsScopedLayers() => AssertNoNewFinding(HouseRuleNames.ThirdParty);

    [Fact]
    public void Baseline_WhenFindingsChecked_HasNoStaleEntry() =>
        Assert.Empty(BaselinePath is null ? [] : ArchitectureBaseline.Load(BaselinePath).Stale(AllFindings()));

    [Fact]
    public void Baseline_WhenWriteEnabled_WritesEveryCurrentFinding()
    {
        var writeEnabled = string.Equals(Environment.GetEnvironmentVariable(ArchitectureBaseline.WriteEnabledVariable), "true", StringComparison.OrdinalIgnoreCase);
        if (BaselinePath is null || !writeEnabled)
            return;

        ArchitectureBaseline.Write(BaselinePath, AllFindings());
    }

    /// <summary>Returns the endpoint requests left without a validator on purpose, each with its reason.</summary>
    protected virtual IEnumerable<ArchitectureExemption> RequestValidatorExemptions => [];

    protected virtual IEnumerable<ThirdPartyScope> ThirdPartyScopes => [];

    protected virtual string? BaselinePath => null;

    private static IReadOnlyList<string> MissingValidators() => RequestValidators.MissingIn(Service.Value.Layers.Values.SelectMany(layer => layer));

    private void AssertNoNewFinding(string rule) => Assert.Empty(ArchitectureBaseline.Load(BaselinePath).Fresh(rule, Findings(rule)));

    private Dictionary<string, IReadOnlyList<string>> AllFindings() =>
        HouseRuleNames.All.ToDictionary(rule => rule, Findings, StringComparer.Ordinal);

    private IReadOnlyList<string> Findings(string rule) => rule switch
    {
        HouseRuleNames.Layout => Service.Value.MissingLayers().Select(layer => $"missing layer {layer}").ToArray(),
        HouseRuleNames.DomainLayer => Service.Value.ViolationsOf(ServiceLayer.Domain),
        HouseRuleNames.ApplicationLayer => Service.Value.ViolationsOf(ServiceLayer.Application),
        HouseRuleNames.InfrastructureLayer => Service.Value.ViolationsOf(ServiceLayer.Infrastructure),
        HouseRuleNames.WebLayer => Service.Value.WebInfrastructureViolations(),
        HouseRuleNames.ReflectionMapper => Service.Value.ReflectionMapperViolations(),
        HouseRuleNames.RequestValidator => ExemptionFilter.Unexempted(MissingValidators(), RequestValidatorExemptions),
        HouseRuleNames.ThirdParty => Service.Value.ThirdPartyViolations(ThirdPartyScopes),
        _ => throw new ArgumentOutOfRangeException(nameof(rule), rule, "Unknown house rule."),
    };
}
