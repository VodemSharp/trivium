using System.Linq.Expressions;
using System.Reflection;
using System.Runtime.CompilerServices;
using Trivium.Tests.Infrastructure;

namespace Trivium.Tests;

public sealed class ReflectionScanTests
{
    [Fact]
    public void TriviumAssembly_DoesNotCallReflection()
    {
        // Arrange
        var assembly = typeof(TriviumContext).Assembly;

        // Act
        var offenders = IlScanner.ScanAssembly(assembly, IsReflection);

        // Assert
        Assert.Empty(offenders);
    }

    [Theory]
    [InlineData(nameof(ReflectionProbes.CallsActivator))]
    [InlineData(nameof(ReflectionProbes.CallsCreateDelegate))]
    [InlineData(nameof(ReflectionProbes.CallsDynamicInvoke))]
    [InlineData(nameof(ReflectionProbes.CallsExpressionCompile))]
    [InlineData(nameof(ReflectionProbes.CallsGetUninitializedObject))]
    [InlineData(nameof(ReflectionProbes.CallsMakeGenericType))]
    [InlineData(nameof(ReflectionProbes.CallsReflectionNamespace))]
    [InlineData(nameof(ReflectionProbes.CallsTypeLookup))]
    public void Scan_WhenTheProbeUsesReflection_ReportsAnOffender(string probeName)
    {
        // Arrange
        var probe = typeof(ReflectionProbes).GetMethod(probeName);
        Assert.NotNull(probe);

        var offenders = new List<string>();

        // Act
        IlScanner.Scan(probe, IsReflection, offenders);

        // Assert
        Assert.NotEmpty(offenders);
    }

    [Fact]
    public void Scan_WhenTheProbeOnlyUsesTypeof_ReportsNothing()
    {
        // Arrange
        var probe = typeof(ReflectionProbes).GetMethod(nameof(ReflectionProbes.UsesTypeOf));
        Assert.NotNull(probe);

        var offenders = new List<string>();

        // Act
        IlScanner.Scan(probe, IsReflection, offenders);

        // Assert
        Assert.Empty(offenders);
    }

    private static bool IsReflection(MethodBase method)
    {
        var declaring = method.DeclaringType;

        if (declaring is null)
        {
            return false;
        }

        if (declaring == typeof(Activator))
        {
            return true;
        }

        if (declaring == typeof(Type))
        {
            return IsTypeReflection(method.Name);
        }

        if (declaring == typeof(Delegate))
        {
            return method.Name is nameof(Delegate.CreateDelegate) or nameof(Delegate.DynamicInvoke);
        }

        if (declaring == typeof(RuntimeHelpers))
        {
            return method.Name == nameof(RuntimeHelpers.GetUninitializedObject);
        }

        var ns = declaring.Namespace;

        if (IsNamespace(ns, "System.Linq.Expressions"))
        {
            return method.Name == "Compile";
        }

        return IsNamespace(ns, "System.Reflection");
    }

    private static bool IsNamespace(string? ns, string name)
    {
        return ns == name
            || (ns is not null && ns.StartsWith(name + ".", StringComparison.Ordinal));
    }

    private static bool IsTypeReflection(string name)
    {
        // typeof(X) compiles to Type.GetTypeFromHandle, so the member lookups and runtime type construction are
        // named instead of banning System.Type outright.
        return name is "GetConstructor"
            or "GetConstructors"
            or "GetEvent"
            or "GetEvents"
            or "GetField"
            or "GetFields"
            or "GetInterfaceMap"
            or "GetMember"
            or "GetMembers"
            or "GetMethod"
            or "GetMethods"
            or "GetNestedType"
            or "GetNestedTypes"
            or "GetProperties"
            or "GetProperty"
            or "GetType"
            or "InvokeMember"
            or "MakeArrayType"
            or "MakeByRefType"
            or "MakeGenericType"
            or "MakePointerType";
    }

    private static class ReflectionProbes
    {
        public static object? CallsActivator(Type type)
        {
            return Activator.CreateInstance(type);
        }

        public static Delegate CallsCreateDelegate()
        {
            return Delegate.CreateDelegate(typeof(Action), typeof(ReflectionProbes), nameof(NoOp));
        }

        public static object? CallsDynamicInvoke(Delegate callback, object?[] args)
        {
            return callback.DynamicInvoke(args);
        }

        public static Func<int> CallsExpressionCompile(Expression<Func<int>> expression)
        {
            return expression.Compile();
        }

        public static object CallsGetUninitializedObject()
        {
            return RuntimeHelpers.GetUninitializedObject(typeof(string));
        }

        public static Type CallsMakeGenericType(Type type)
        {
            return type.MakeGenericType(typeof(int));
        }

        public static MethodBase? CallsReflectionNamespace(Module module)
        {
            return module.ResolveMethod(0);
        }

        public static MethodInfo? CallsTypeLookup(Type type)
        {
            return type.GetMethod(nameof(NoOp));
        }

        public static Type UsesTypeOf()
        {
            return typeof(ReflectionProbes);
        }

        public static void NoOp()
        {
        }
    }
}
