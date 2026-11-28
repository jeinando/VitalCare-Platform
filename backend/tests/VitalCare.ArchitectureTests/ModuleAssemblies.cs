using System.Reflection;

namespace VitalCare.ArchitectureTests;

/// <summary>
/// Finds the module assemblies (VitalCare.Modules.{Module}.{Layer}) next to the test binaries.
/// Project references are copied to the output folder even when no type is used from them.
/// </summary>
internal static class ModuleAssemblies
{
    private const string Prefix = "VitalCare.Modules.";

    public static readonly IReadOnlyList<string> Layers = ["Domain", "Application", "Infrastructure", "Contracts"];

    private static readonly Lazy<IReadOnlyDictionary<(string Module, string Layer), Assembly>> Loaded = new(Discover);

    public static IReadOnlyCollection<string> ModuleNames =>
        Loaded.Value.Keys.Select(key => key.Module).Distinct().Order().ToList();

    public static bool Has(string module, string layer) => Loaded.Value.ContainsKey((module, layer));

    public static Assembly Get(string module, string layer) => Loaded.Value[(module, layer)];

    public static string NamespaceOf(string module, string layer) => $"{Prefix}{module}.{layer}";

    private static IReadOnlyDictionary<(string Module, string Layer), Assembly> Discover()
    {
        var assemblies = new Dictionary<(string Module, string Layer), Assembly>();

        foreach (var file in Directory.GetFiles(AppContext.BaseDirectory, $"{Prefix}*.dll"))
        {
            var parts = Path.GetFileNameWithoutExtension(file).Split('.');
            if (parts.Length != 4 || !Layers.Contains(parts[3]))
            {
                continue;
            }

            assemblies[(parts[2], parts[3])] = Assembly.LoadFrom(file);
        }

        return assemblies;
    }
}
