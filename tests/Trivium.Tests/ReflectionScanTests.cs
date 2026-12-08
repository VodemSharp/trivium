using System.Buffers.Binary;
using System.Linq.Expressions;
using System.Reflection;
using System.Reflection.Emit;
using System.Runtime.CompilerServices;

namespace Trivium.Tests;

public sealed class ReflectionScanTests
{
    private const BindingFlags AllMembers =
        BindingFlags.Public
        | BindingFlags.NonPublic
        | BindingFlags.Static
        | BindingFlags.Instance
        | BindingFlags.DeclaredOnly;

    private static readonly Dictionary<short, OpCode> _opCodesByValue = CreateOpCodeMap();

    [Fact]
    public void TriviumAssembly_DoesNotCallReflection()
    {
        // Arrange
        var assembly = typeof(TriviumContext).Assembly;
        var offenders = new List<string>();

        // Act
        foreach (var type in assembly.GetTypes())
        {
            foreach (var method in type.GetMethods(AllMembers))
            {
                Scan(method, offenders);
            }

            foreach (var constructor in type.GetConstructors(AllMembers))
            {
                Scan(constructor, offenders);
            }
        }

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
        var probe = typeof(ReflectionProbes).GetMethod(probeName)!;
        var offenders = new List<string>();

        // Act
        Scan(probe, offenders);

        // Assert
        Assert.NotEmpty(offenders);
    }

    [Fact]
    public void Scan_WhenTheProbeOnlyUsesTypeof_ReportsNothing()
    {
        // Arrange
        var probe = typeof(ReflectionProbes).GetMethod(nameof(ReflectionProbes.UsesTypeOf))!;
        var offenders = new List<string>();

        // Act
        Scan(probe, offenders);

        // Assert
        Assert.Empty(offenders);
    }

    private static void Scan(MethodBase method, List<string> offenders)
    {
        var body = method.GetMethodBody();

        if (body?.GetILAsByteArray() is not { } bytes)
        {
            return;
        }

        var module = method.Module;
        var offset = 0;

        while (offset < bytes.Length)
        {
            var opcode = ReadOpCode(bytes, ref offset);

            if (opcode.OperandType != OperandType.InlineMethod)
            {
                offset += GetOperandSize(opcode, bytes, offset);

                continue;
            }

            var token = BinaryPrimitives.ReadInt32LittleEndian(bytes.AsSpan(offset));
            offset += sizeof(int);

            if (Resolve(module, token) is { } target && IsReflection(target))
            {
                offenders.Add($"{Describe(method)} calls {Describe(target)}.");
            }
        }
    }

    private static MethodBase? Resolve(Module module, int token)
    {
        try
        {
            return module.ResolveMethod(token);
        }
        catch (ArgumentException)
        {
            return null;
        }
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

    private static string Describe(MethodBase method)
    {
        var type = method.DeclaringType;

        return type is null ? method.Name : $"{type.FullName ?? type.Name}.{method.Name}";
    }

    private static OpCode ReadOpCode(byte[] bytes, ref int offset)
    {
        var first = bytes[offset++];
        short value;

        if (first == 0xFE)
        {
            value = (short)(0xFE00 | bytes[offset++]);
        }
        else
        {
            value = first;
        }

        return _opCodesByValue[value];
    }

    private static int GetOperandSize(OpCode opcode, byte[] bytes, int offset)
    {
        return opcode.OperandType switch
        {
            OperandType.InlineNone => 0,
            OperandType.ShortInlineI or OperandType.ShortInlineVar or OperandType.ShortInlineBrTarget => 1,
            OperandType.InlineVar => 2,
            OperandType.ShortInlineR => 4,
            OperandType.InlineI
                or OperandType.InlineBrTarget
                or OperandType.InlineField
                or OperandType.InlineMethod
                or OperandType.InlineSig
                or OperandType.InlineString
                or OperandType.InlineTok
                or OperandType.InlineType => 4,
            OperandType.InlineI8 or OperandType.InlineR => 8,
            OperandType.InlineSwitch => 4 + 4 * BinaryPrimitives.ReadInt32LittleEndian(bytes.AsSpan(offset)),
            _ => 0
        };
    }

    private static Dictionary<short, OpCode> CreateOpCodeMap()
    {
        var map = new Dictionary<short, OpCode>();

        foreach (var field in typeof(OpCodes).GetFields(BindingFlags.Public | BindingFlags.Static))
        {
            if (field.GetValue(null) is OpCode opcode)
            {
                map[opcode.Value] = opcode;
            }
        }

        return map;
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
