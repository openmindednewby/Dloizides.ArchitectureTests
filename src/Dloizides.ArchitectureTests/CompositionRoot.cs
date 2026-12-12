using System;
using System.Linq;

namespace Dloizides.ArchitectureTests;

internal static class CompositionRoot
{
    private const string ProgramName = "Program";
    private const string RegistrationSuffix = "ServiceCollectionExtensions";

    public static bool Contains(string typeFullName)
    {
        var outermost = typeFullName.Split('/', '+')[0];
        var name = outermost.Split('.').Last();
        return string.Equals(name, ProgramName, StringComparison.Ordinal)
            || name.EndsWith(RegistrationSuffix, StringComparison.Ordinal);
    }
}
