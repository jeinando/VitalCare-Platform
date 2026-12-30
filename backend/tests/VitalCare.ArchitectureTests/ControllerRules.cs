using System.Reflection;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using NetArchTest.Rules;

namespace VitalCare.ArchitectureTests;

/// <summary>The controller rules of ADR-008. Each one returns the violations it finds.</summary>
internal static partial class ControllerRules
{
    /// <summary>The same types ASP.NET Core treats as controllers, public or not.</summary>
    public static IEnumerable<Type> ControllersIn(Assembly assembly) =>
        assembly.GetTypes().Where(type =>
            type is { IsClass: true, IsAbstract: false }
            && !type.IsDefined(typeof(NonControllerAttribute))
            && (type.Name.EndsWith("Controller", StringComparison.Ordinal)
                || type.IsDefined(typeof(ControllerAttribute))));

    public static IEnumerable<string> OutsideInfrastructure(IEnumerable<Type> controllers) =>
        controllers
            .Where(controller => !ControllersNamespace().IsMatch(controller.Namespace ?? string.Empty))
            .Select(controller => controller.FullName!);

    public static IEnumerable<string> UsingTheDatabase(IEnumerable<Type> controllers) =>
        controllers
            .GroupBy(controller => controller.Assembly)
            .SelectMany(group => TypesUsingTheDatabase(group.Key).Intersect(group.Select(type => type.FullName!)));

    /// <summary>
    /// Every action declares exactly one of [Authorize(Policy = ...)] and [AllowAnonymous]. [AllowAnonymous]
    /// is not accepted on the controller, because there it overrides the policy of every action.
    /// </summary>
    public static IEnumerable<string> WithoutAuthorization(IEnumerable<Type> controllers) =>
        controllers.SelectMany(controller =>
            controller.IsDefined(typeof(AllowAnonymousAttribute))
                ? [$"{controller.FullName} has [AllowAnonymous] on the controller"]
                : ActionsOf(controller)
                    .Where(action => !DeclaresAuthorization(action))
                    .Select(action => $"{controller.FullName}.{action.Name}"));

    private static IEnumerable<string> TypesUsingTheDatabase(Assembly assembly) =>
        Types.InAssembly(assembly)
            .ShouldNot()
            .HaveDependencyOnAny("Microsoft.EntityFrameworkCore", $"{assembly.GetName().Name}.Persistence")
            .GetResult()
            .FailingTypeNames ?? [];

    private static IEnumerable<MethodInfo> ActionsOf(Type controller) =>
        controller.GetMethods(BindingFlags.Public | BindingFlags.Instance)
            .Where(method => !method.IsSpecialName
                && !method.IsDefined(typeof(NonActionAttribute))
                && method.GetBaseDefinition().DeclaringType != typeof(object)
                && method.DeclaringType != typeof(ControllerBase));

    private static bool DeclaresAuthorization(MethodInfo action)
    {
        var policies = action.GetCustomAttributes<AuthorizeAttribute>().ToList();
        return action.IsDefined(typeof(AllowAnonymousAttribute))
            ? policies.Count == 0
            : policies.Exists(authorize => !string.IsNullOrWhiteSpace(authorize.Policy));
    }

    [GeneratedRegex(@"^VitalCare\.Modules\.\w+\.Infrastructure\.Controllers(\.|$)")]
    private static partial Regex ControllersNamespace();
}
