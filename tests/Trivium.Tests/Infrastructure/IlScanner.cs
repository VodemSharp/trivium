using System.Buffers.Binary;
using System.Reflection;
using System.Reflection.Emit;

namespace Trivium.Tests.Infrastructure;

/// <summary>Scans compiled IL for calls that match a predicate, shared by the reflection and host-path tests.</summary>
internal static class IlScanner
{
    private static readonly Dictionary<short, OpCode> _opCodesByValue = CreateOpCodeMap();

    internal const BindingFlags AllMembers =
        BindingFlags.Public
        | BindingFlags.NonPublic
        | BindingFlags.Static
        | BindingFlags.Instance
        | BindingFlags.DeclaredOnly;

    /// <summary>Scans every method and constructor in an assembly.</summary>
    /// <param name="assembly">The assembly to scan.</param>
    /// <param name="isOffender">The predicate that identifies a forbidden call target.</param>
    /// <param name="shouldScan">An optional filter over the methods that are scanned.</param>
    /// <returns>One description per offending call.</returns>
    internal static IReadOnlyList<string> ScanAssembly(
        Assembly assembly,
        Func<MethodBase, bool> isOffender,
        Func<MethodBase, bool>? shouldScan = null)
    {
        var offenders = new List<string>();

        foreach (var type in assembly.GetTypes())
        {
            foreach (var method in type.GetMethods(AllMembers))
            {
                if (shouldScan is null || shouldScan(method))
                {
                    Scan(method, isOffender, offenders);
                }
            }

            foreach (var constructor in type.GetConstructors(AllMembers))
            {
                if (shouldScan is null || shouldScan(constructor))
                {
                    Scan(constructor, isOffender, offenders);
                }
            }
        }

        return offenders;
    }

    /// <summary>Scans one method body for calls that match the predicate.</summary>
    /// <param name="method">The method or constructor to scan.</param>
    /// <param name="isOffender">The predicate that identifies a forbidden call target.</param>
    /// <param name="offenders">The collection that receives one description per offending call.</param>
    internal static void Scan(MethodBase method, Func<MethodBase, bool> isOffender, ICollection<string> offenders)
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

            if (Resolve(module, token) is { } target && isOffender(target))
            {
                offenders.Add($"{Describe(method)} calls {Describe(target)}.");
            }
        }
    }

    /// <summary>Describes a method for an assertion message.</summary>
    /// <param name="method">The method to describe.</param>
    /// <returns>The declaring type and method name.</returns>
    internal static string Describe(MethodBase method)
    {
        var type = method.DeclaringType;

        return type is null ? method.Name : $"{type.FullName ?? type.Name}.{method.Name}";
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
}
