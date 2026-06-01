using System.Reflection;
using ECommerce.Shared.Domain;
using NetArchTest.Rules;

namespace ECommerce.ArchitectureTests;

public sealed class ModuleBoundaryTests
{
    private static readonly Assembly[] ModuleAssemblies =
    [
        typeof(ECommerce.Modules.Catalog.Module).Assembly,
        typeof(ECommerce.Modules.Inventory.Module).Assembly,
        typeof(ECommerce.Modules.Orders.Module).Assembly,
        typeof(ECommerce.Modules.Payments.Module).Assembly,
        typeof(ECommerce.Modules.Users.Module).Assembly
    ];

    private static readonly string[] ModuleNamespaces =
    [
        "ECommerce.Modules.Catalog",
        "ECommerce.Modules.Inventory",
        "ECommerce.Modules.Orders",
        "ECommerce.Modules.Payments",
        "ECommerce.Modules.Users"
    ];

    [Fact]
    public void Modules_should_not_reference_each_other_directly()
    {
        foreach (var assembly in ModuleAssemblies)
        {
            var ownNamespace = assembly.GetName().Name!;
            var forbiddenNamespaces = ModuleNamespaces
                .Where(moduleNamespace => moduleNamespace != ownNamespace)
                .ToArray();

            foreach (var forbiddenNamespace in forbiddenNamespaces)
            {
                var result = Types
                    .InAssembly(assembly)
                    .Should()
                    .NotHaveDependencyOn(forbiddenNamespace)
                    .GetResult();

                Assert.True(
                    result.IsSuccessful,
                    $"{ownNamespace} must not depend on {forbiddenNamespace}. Failing types: {FormatFailingTypes(result)}");
            }
        }
    }

    [Fact]
    public void Domain_should_not_depend_on_infrastructure_or_presentation()
    {
        foreach (var assembly in ModuleAssemblies)
        {
            var moduleNamespace = assembly.GetName().Name!;

            AssertNoDependency(
                assembly,
                $"{moduleNamespace}.Domain",
                $"{moduleNamespace}.Infrastructure");

            AssertNoDependency(
                assembly,
                $"{moduleNamespace}.Domain",
                $"{moduleNamespace}.Presentation");
        }
    }

    [Fact]
    public void Endpoints_should_not_access_persistence_directly()
    {
        foreach (var assembly in ModuleAssemblies)
        {
            var moduleNamespace = assembly.GetName().Name!;

            AssertNoDependency(
                assembly,
                $"{moduleNamespace}.Presentation.Endpoints",
                $"{moduleNamespace}.Infrastructure.Persistence");
        }
    }

    [Fact]
    public void Presentation_should_not_depend_on_entity_framework()
    {
        foreach (var assembly in ModuleAssemblies)
        {
            var moduleNamespace = assembly.GetName().Name!;

            AssertNoDependency(
                assembly,
                $"{moduleNamespace}.Presentation",
                "Microsoft.EntityFrameworkCore");
        }
    }

    [Fact]
    public void Application_and_infrastructure_should_not_depend_on_presentation()
    {
        foreach (var assembly in ModuleAssemblies)
        {
            var moduleNamespace = assembly.GetName().Name!;

            AssertNoDependency(
                assembly,
                $"{moduleNamespace}.Application",
                $"{moduleNamespace}.Presentation");

            AssertNoDependency(
                assembly,
                $"{moduleNamespace}.Infrastructure",
                $"{moduleNamespace}.Presentation");
        }
    }

    [Fact]
    public void DbContexts_should_live_only_in_module_persistence_namespaces()
    {
        foreach (var assembly in ModuleAssemblies)
        {
            var moduleNamespace = assembly.GetName().Name!;
            var dbContextTypes = assembly
                .GetTypes()
                .Where(type => InheritsFrom(type, "Microsoft.EntityFrameworkCore.DbContext"))
                .ToArray();

            Assert.NotEmpty(dbContextTypes);
            Assert.All(dbContextTypes, type =>
            {
                Assert.StartsWith($"{moduleNamespace}.Infrastructure.Persistence", type.Namespace);
            });
        }
    }

    [Fact]
    public void Shared_should_not_depend_on_modules()
    {
        var sharedAssembly = typeof(Entity<>).Assembly;

        foreach (var moduleNamespace in ModuleNamespaces)
        {
            var result = Types
                .InAssembly(sharedAssembly)
                .Should()
                .NotHaveDependencyOn(moduleNamespace)
                .GetResult();

            Assert.True(
                result.IsSuccessful,
                $"Shared must not depend on {moduleNamespace}. Failing types: {FormatFailingTypes(result)}");
        }
    }

    [Fact]
    public void Integration_event_consumers_should_have_unique_inbox_names()
    {
        var consumerNames = ModuleAssemblies
            .SelectMany(assembly => assembly.GetTypes())
            .Where(type => type.Namespace?.Contains(".Infrastructure.Messaging.Consumers", StringComparison.Ordinal) == true)
            .Select(type => new
            {
                Type = type,
                Field = type.GetField("ConsumerName", BindingFlags.NonPublic | BindingFlags.Static)
            })
            .Where(item => item.Field is not null)
            .Select(item => new
            {
                item.Type,
                Name = (string)item.Field!.GetRawConstantValue()!
            })
            .ToArray();

        Assert.NotEmpty(consumerNames);

        var duplicateNames = consumerNames
            .GroupBy(item => item.Name)
            .Where(group => group.Count() > 1)
            .Select(group => group.Key)
            .ToArray();

        Assert.True(
            duplicateNames.Length == 0,
            $"Inbox consumer names must be unique across modules. Duplicates: {string.Join(", ", duplicateNames)}");
    }

    private static void AssertNoDependency(Assembly assembly, string sourceNamespace, string forbiddenNamespace)
    {
        var result = Types
            .InAssembly(assembly)
            .That()
            .ResideInNamespace(sourceNamespace)
            .Should()
            .NotHaveDependencyOn(forbiddenNamespace)
            .GetResult();

        Assert.True(
            result.IsSuccessful,
            $"{sourceNamespace} must not depend on {forbiddenNamespace}. Failing types: {FormatFailingTypes(result)}");
    }

    private static string FormatFailingTypes(TestResult result)
    {
        return result.FailingTypes is null || !result.FailingTypes.Any()
            ? "<none>"
            : string.Join(", ", result.FailingTypes.Select(type => type.FullName));
    }

    private static bool InheritsFrom(Type type, string fullBaseTypeName)
    {
        for (var current = type.BaseType; current is not null; current = current.BaseType)
        {
            if (current.FullName == fullBaseTypeName)
            {
                return true;
            }
        }

        return false;
    }
}
