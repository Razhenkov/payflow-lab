using System.Reflection;
using PayFlowLab.Application.Merchants.Contracts;
using PayFlowLab.Domain.Merchants;
using PayFlowLab.Infrastructure.Persistence;

namespace PayFlowLab.UnitTests.Architecture;

/// <summary>
/// Enforces ADR-001: modules (Transactions, Merchants, …) may use each other only through the other module's
/// <c>Contracts</c> namespace, and the layer projects keep their dependency direction.
/// Dependencies are read from signatures, fields (including compiler-generated ones, so async locals count),
/// base types and generic arguments. That catches injected services and data passed between modules.
/// </summary>
public class ModuleBoundaryTests
{
    private const BindingFlags AllMembers =
        BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static |
        BindingFlags.DeclaredOnly;

    private static readonly Assembly[] ProductionAssemblies =
    [
        typeof(Merchant).Assembly,               // Domain
        typeof(IMerchantDirectory).Assembly,     // Application
        typeof(PayFlowLabDbContext).Assembly     // Infrastructure
    ];

    private static readonly string[] Modules = ["Transactions", "Merchants"];

    public static TheoryData<string, string> ModulePairs()
    {
        var data = new TheoryData<string, string>();
        foreach (var from in Modules)
        {
            foreach (var to in Modules.Where(m => m != from))
            {
                data.Add(from, to);
            }
        }

        return data;
    }

    [Theory]
    [MemberData(nameof(ModulePairs))]
    public void Module_UsesOtherModulesOnlyThroughTheirContracts(string from, string to)
    {
        var violations = ProductionAssemblies
            .SelectMany(a => a.GetTypes())
            .Where(t => ModuleOf(t) == from)
            .SelectMany(t => ReferencedTypes(t)
                .Where(r => ModuleOf(r) == to && !IsContract(r))
                .Select(r => $"{t.FullName} -> {r.FullName}"))
            .Distinct()
            .Order()
            .ToArray();

        Assert.True(violations.Length == 0,
            $"{from} must use {to} only through PayFlowLab.*.{to}.Contracts:\n" + string.Join("\n", violations));
    }

    [Fact]
    public void Domain_DependsOnNoOtherLayer()
    {
        AssertNoReference(typeof(Merchant).Assembly, "PayFlowLab.Application", "PayFlowLab.Infrastructure", "PayFlowLab.Api");
    }

    [Fact]
    public void Application_DoesNotDependOnInfrastructureOrApi()
    {
        AssertNoReference(typeof(IMerchantDirectory).Assembly, "PayFlowLab.Infrastructure", "PayFlowLab.Api");
    }

    [Fact]
    public void Checker_DetectsTheKnownAllowedDependency()
    {
        // Guards the checker itself: the purchase flow does use the Merchants contract.
        var purchaseHandler = typeof(PayFlowLab.Application.Transactions.CreatePurchase.CreatePurchaseHandler);

        Assert.Contains(typeof(IMerchantDirectory), ReferencedTypes(purchaseHandler));
    }

    private static void AssertNoReference(Assembly assembly, params string[] forbidden)
    {
        var references = assembly.GetReferencedAssemblies().Select(a => a.Name).ToArray();

        Assert.DoesNotContain(references, name => forbidden.Contains(name));
    }

    /// <summary>The module a type belongs to: the namespace segment after the layer, e.g. PayFlowLab.Application.Merchants.X → Merchants.</summary>
    private static string? ModuleOf(Type type)
    {
        var segments = (type.Namespace ?? string.Empty).Split('.');

        return segments.Length >= 3 && segments[0] == "PayFlowLab" && Modules.Contains(segments[2])
            ? segments[2]
            : null;
    }

    private static bool IsContract(Type type) =>
        (type.Namespace ?? string.Empty).Split('.') is [_, _, _, "Contracts", ..];

    private static IEnumerable<Type> ReferencedTypes(Type type)
    {
        var direct = new List<Type?> { type.BaseType };
        direct.AddRange(type.GetInterfaces());
        direct.AddRange(type.GetFields(AllMembers).Select(f => f.FieldType));
        direct.AddRange(type.GetProperties(AllMembers).Select(p => p.PropertyType));

        foreach (var constructor in type.GetConstructors(AllMembers))
        {
            direct.AddRange(constructor.GetParameters().Select(p => p.ParameterType));
        }

        foreach (var method in type.GetMethods(AllMembers))
        {
            direct.Add(method.ReturnType);
            direct.AddRange(method.GetParameters().Select(p => p.ParameterType));
        }

        // Compiler-generated nested types (async state machines, closures) hold locals and captured values.
        var nested = type.GetNestedTypes(AllMembers).SelectMany(ReferencedTypes);

        return direct.OfType<Type>().SelectMany(Expand).Concat(nested).Distinct();
    }

    private static IEnumerable<Type> Expand(Type type)
    {
        if (type.HasElementType)
        {
            return Expand(type.GetElementType()!);
        }

        if (type.IsGenericType)
        {
            return type.GetGenericArguments().SelectMany(Expand).Append(type.GetGenericTypeDefinition());
        }

        return [type];
    }
}
