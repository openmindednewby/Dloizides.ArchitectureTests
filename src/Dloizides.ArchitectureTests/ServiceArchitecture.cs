using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using IType = ArchUnitNET.Domain.IType;
using Architecture = ArchUnitNET.Domain.Architecture;
using ArchUnitNET.Loader;
using static ArchUnitNET.Fluent.ArchRuleDefinition;

namespace Dloizides.ArchitectureTests;

/// <summary>One service's layer assemblies, loaded once, checked against PAT-LAYER-1.</summary>
public sealed class ServiceArchitecture
{
    private readonly Architecture _architecture;

    private ServiceArchitecture(IReadOnlyDictionary<ServiceLayer, Assembly[]> layers, Architecture architecture)
    {
        Layers = layers;
        _architecture = architecture;
    }

    /// <summary>The layers found, each with its assemblies; a missing layer has no entry.</summary>
    public IReadOnlyDictionary<ServiceLayer, Assembly[]> Layers { get; }

    /// <summary>Loads the layers that sit next to the given web assembly.</summary>
    public static ServiceArchitecture Load(Assembly webAssembly)
    {
        var layers = LayerAssemblies.Find(webAssembly);
        var architecture = new ArchLoader().LoadAssemblies(layers.Values.SelectMany(assemblies => assemblies).ToArray()).Build();
        return new ServiceArchitecture(layers, architecture);
    }

    /// <summary>Describes every type in the layer that uses a type of an outer layer.</summary>
    public IReadOnlyList<string> ViolationsOf(ServiceLayer layer)
    {
        if (!Layers.TryGetValue(layer, out var inner))
            return [];
        var outer = Layers.Where(pair => pair.Key > layer).SelectMany(pair => pair.Value).ToArray();
        if (outer.Length == 0)
            return [];

        var rule = Types().That().ResideInAssembly(inner[0], inner[1..])
            .Should().NotDependOnAny(Types().That().ResideInAssembly(outer[0], outer[1..]))
            .Because($"PAT-LAYER-1 \"Clean Architecture layer direction\": {layer} must not use an outer layer");
        return rule.Evaluate(_architecture).Where(result => !result.Passed).Select(result => result.Description).ToArray();
    }

    /// <summary>Returns the layers with no assembly next to the web assembly, innermost first.</summary>
    public IReadOnlyList<ServiceLayer> MissingLayers() =>
        Enum.GetValues<ServiceLayer>().Where(layer => !Layers.ContainsKey(layer)).ToArray();

    /// <summary>Describes every Web type outside the composition root that uses an Infrastructure type.</summary>
    public IReadOnlyList<string> WebInfrastructureViolations()
    {
        if (!Layers.TryGetValue(ServiceLayer.Web, out var web) || !Layers.TryGetValue(ServiceLayer.Infrastructure, out var infrastructure))
            return [];

        var rule = Types().That().ResideInAssembly(web[0], web[1..])
            .Should().NotDependOnAny(Types().That().ResideInAssembly(infrastructure[0], infrastructure[1..]))
            .Because("ARCH-LAYER-1 \"Clean Architecture in every service\": Web names Infrastructure only in Program or *ServiceCollectionExtensions");
        return rule.Evaluate(_architecture)
            .Where(result => !result.Passed && result.EvaluatedObject is IType type && !CompositionRoot.Contains(type.FullName))
            .Select(result => result.Description)
            .ToArray();
    }

    /// <summary>Describes every type that uses a reflection mapper (MAP-1).</summary>
    public IReadOnlyList<string> ReflectionMapperViolations() =>
        _architecture.Types
            .SelectMany(type => type.Dependencies
                .Where(dependency => ReflectionMappers.IsMapperType(dependency.Target.FullName))
                .Select(dependency => $"{type.FullName} uses {dependency.Target.FullName}: MAP-1 \"No reflection-based mappers\", map by hand or with Mapperly"))
            .Distinct(StringComparer.Ordinal)
            .ToArray();

    /// <summary>Describes every type that uses a scoped third-party package outside the package's layers.</summary>
    public IReadOnlyList<string> ThirdPartyViolations(IEnumerable<ThirdPartyScope> scopes)
    {
        var scoped = scopes.ToArray();
        if (scoped.Length == 0)
            return [];
        return Layers
            .SelectMany(pair => ThirdPartyViolationsIn(pair.Key, pair.Value, scoped))
            .Distinct(StringComparer.Ordinal)
            .ToArray();
    }

    private IEnumerable<string> ThirdPartyViolationsIn(ServiceLayer layer, Assembly[] assemblies, ThirdPartyScope[] scoped) =>
        Types().That().ResideInAssembly(assemblies[0], assemblies[1..]).GetObjects(_architecture)
            .SelectMany(type => type.Dependencies
                .Select(dependency => dependency.Target.FullName)
                .SelectMany(target => scoped
                    .Where(scope => scope.Matches(target) && !scope.Layers.Contains(layer))
                    .Select(scope => $"{type.FullName} uses {target}: ThirdParty_OnlyThroughWrapper, {scope.Package} is scoped to {string.Join(", ", scope.Layers)}, not {layer}")));
}
