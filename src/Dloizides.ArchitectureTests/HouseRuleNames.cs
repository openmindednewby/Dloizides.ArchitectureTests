using System.Collections.Generic;

namespace Dloizides.ArchitectureTests;

internal static class HouseRuleNames
{
    public const string Layout = "Layout";
    public const string DomainLayer = "DomainLayer";
    public const string ApplicationLayer = "ApplicationLayer";
    public const string InfrastructureLayer = "InfrastructureLayer";
    public const string WebLayer = "WebLayer";
    public const string ReflectionMapper = "ReflectionMapper";
    public const string RequestValidator = "RequestValidator";
    public const string ThirdParty = "ThirdParty_OnlyThroughWrapper";

    public static IReadOnlyList<string> All { get; } =
        [Layout, DomainLayer, ApplicationLayer, InfrastructureLayer, WebLayer, ReflectionMapper, RequestValidator, ThirdParty];
}
