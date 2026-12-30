using System.Reflection;
using VitalCare.ArchitectureTests.Samples;
using VitalCare.Modules.Sample.Infrastructure.Controllers;

namespace VitalCare.ArchitectureTests;

/// <summary>Enforces the controller rules of ADR-008, and checks with samples that each rule finds violations.</summary>
public sealed class ControllerTests
{
    private static readonly Type[] ValidSample = [typeof(ValidController)];

    [Fact]
    public void Controllers_live_in_the_infrastructure_of_a_module() =>
        ControllerRules.OutsideInfrastructure(ProductionControllers()).ShouldBeEmpty();

    [Fact]
    public void Controllers_do_not_use_the_database() =>
        ControllerRules.UsingTheDatabase(ProductionControllers()).ShouldBeEmpty();

    [Fact]
    public void Every_action_declares_its_authorization() =>
        ControllerRules.WithoutAuthorization(ProductionControllers()).ShouldBeEmpty();

    [Fact]
    public void Samples_are_recognized_as_controllers() =>
        ControllerRules.ControllersIn(typeof(ControllerTests).Assembly)
            .ShouldBe([typeof(ValidController), typeof(DatabaseController), typeof(OpenController), typeof(UndeclaredController)], ignoreOrder: true);

    [Fact]
    public void A_valid_controller_breaks_no_rule()
    {
        ControllerRules.OutsideInfrastructure(ValidSample).ShouldBeEmpty();
        ControllerRules.UsingTheDatabase(ValidSample).ShouldBeEmpty();
        ControllerRules.WithoutAuthorization(ValidSample).ShouldBeEmpty();
    }

    [Fact]
    public void A_controller_outside_infrastructure_is_found() =>
        ControllerRules.OutsideInfrastructure([typeof(DatabaseController)]).ShouldHaveSingleItem();

    [Fact]
    public void A_controller_that_uses_a_DbContext_is_found() =>
        ControllerRules.UsingTheDatabase([typeof(DatabaseController)]).ShouldHaveSingleItem();

    [Fact]
    public void Actions_without_a_clear_authorization_are_found() =>
        ControllerRules.WithoutAuthorization([typeof(UndeclaredController)])
            .Select(violation => violation.Split('.')[^1])
            .ShouldBe(["Nothing", "NoPolicy", "Both"], ignoreOrder: true);

    [Fact]
    public void AllowAnonymous_on_the_controller_is_found() =>
        ControllerRules.WithoutAuthorization([typeof(OpenController)]).ShouldHaveSingleItem();

    /// <summary>Every VitalCare assembly next to the tests: the host, the shared projects and all the modules.</summary>
    private static List<Type> ProductionControllers()
    {
        var files = Directory.GetFiles(AppContext.BaseDirectory, "VitalCare.*.dll")
            .Where(file => Path.GetFileNameWithoutExtension(file) != typeof(ControllerTests).Assembly.GetName().Name)
            .ToList();
        files.ShouldContain(file => file.EndsWith("VitalCare.Api.dll", StringComparison.Ordinal));
        return files.Select(Assembly.LoadFrom).SelectMany(ControllerRules.ControllersIn).ToList();
    }
}
