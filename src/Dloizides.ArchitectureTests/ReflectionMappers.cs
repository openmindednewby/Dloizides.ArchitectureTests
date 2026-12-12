using System;
using System.Collections.Generic;
using System.Linq;

namespace Dloizides.ArchitectureTests;

internal static class ReflectionMappers
{
    private static readonly IReadOnlyList<string> Namespaces =
    [
        "AutoMapper",
        "Mapster",
        "MapsterMapper",
        "ExpressMapper",
        "Nelibur.ObjectMapper",
    ];

    public static bool IsMapperType(string typeFullName) =>
        Namespaces.Any(prefix => typeFullName.StartsWith(prefix + ".", StringComparison.Ordinal));
}
