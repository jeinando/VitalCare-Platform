using NetArchTest.Rules;

namespace VitalCare.ArchitectureTests;

/// <summary>Enforces the dependency rules of ADR-008.</summary>
public sealed class ModuleDependencyTests
{
    private static readonly string[] InnerLayers = ["Domain", "Application", "Infrastructure"];

    [Fact]
    public void At_least_one_module_exists()
    {
        ModuleAssemblies.ModuleNames.ShouldNotBeEmpty();
    }

    [Fact]
    public void Every_module_has_the_four_layers()
    {
        foreach (var module in ModuleAssemblies.ModuleNames)
        {
            foreach (var layer in ModuleAssemblies.Layers)
            {
                ModuleAssemblies.Has(module, layer).ShouldBeTrue($"{module} is missing its {layer} project.");
            }
        }
    }

    [Fact]
    public void Domain_does_not_depend_on_outer_layers()
    {
        foreach (var module in ModuleAssemblies.ModuleNames)
        {
            AssertNoDependency(module, "Domain", "Application", "Infrastructure", "Contracts");
        }
    }

    [Fact]
    public void Application_does_not_depend_on_infrastructure()
    {
        foreach (var module in ModuleAssemblies.ModuleNames)
        {
            AssertNoDependency(module, "Application", "Infrastructure");
        }
    }

    [Fact]
    public void Contracts_do_not_depend_on_the_inside_of_the_module()
    {
        foreach (var module in ModuleAssemblies.ModuleNames)
        {
            AssertNoDependency(module, "Contracts", "Domain", "Application", "Infrastructure");
        }
    }

    [Fact]
    public void Modules_only_use_each_others_contracts()
    {
        var modules = ModuleAssemblies.ModuleNames;

        foreach (var module in modules)
        {
            var forbidden = modules
                .Where(other => other != module)
                .SelectMany(other => InnerLayers
                    .Select(layer => ModuleAssemblies.NamespaceOf(other, layer)))
                .ToArray();

            if (forbidden.Length == 0)
            {
                continue;
            }

            foreach (var layer in ModuleAssemblies.Layers)
            {
                var result = Types.InAssembly(ModuleAssemblies.Get(module, layer))
                    .ShouldNot()
                    .HaveDependencyOnAny(forbidden)
                    .GetResult();

                result.IsSuccessful.ShouldBeTrue(
                    $"{module}.{layer} uses another module directly: {Describe(result)}");
            }
        }
    }

    private static void AssertNoDependency(string module, string layer, params string[] forbiddenLayers)
    {
        var forbidden = forbiddenLayers.Select(other => ModuleAssemblies.NamespaceOf(module, other)).ToArray();

        var result = Types.InAssembly(ModuleAssemblies.Get(module, layer))
            .ShouldNot()
            .HaveDependencyOnAny(forbidden)
            .GetResult();

        result.IsSuccessful.ShouldBeTrue($"{module}.{layer} breaks the dependency rule: {Describe(result)}");
    }

    private static string Describe(TestResult result) =>
        string.Join(", ", result.FailingTypeNames ?? []);
}
