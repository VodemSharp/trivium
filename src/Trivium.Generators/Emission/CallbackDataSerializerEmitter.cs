using System.Collections.Immutable;
using System.Globalization;
using System.Text;
using Microsoft.CodeAnalysis.CSharp;
using Trivium.Generators.Handlers;

namespace Trivium.Generators.Emission;

/// <summary>
/// Emits the compact callback-data codec. Each payload gets an <c>Encode</c> overload that writes the version field and
/// name-derived keys under Telegram's 64-byte limit, and a <c>TryDecode…</c> method that returns a typed result.
/// </summary>
internal static class CallbackDataSerializerEmitter
{
    internal const string HintName = "TriviumCallbackDataSerializer.g.cs";

    private const string Malformed =
        "new(null, global::Trivium.Routing.CallbackDataDecodeFailure.Malformed)";

    private const string UnsupportedVersion =
        "new(null, global::Trivium.Routing.CallbackDataDecodeFailure.UnsupportedVersion)";

    internal static string Emit(ImmutableArray<CallbackDataDeclaration> payloads)
    {
        var ordered = payloads
            .OrderBy(static payload => payload.TypeName, StringComparer.Ordinal)
            .ToArray();

        var decodeNames = CreateDecodeNames(ordered);
        var file = new GeneratedFile();

        file.AppendLine(
            "/// <summary>The compact callback-data codec generated from the [CallbackData] payloads.</summary>");
        file.AppendGeneratedCodeAttribute();
        file.AppendLine("internal static class TriviumCallbackDataSerializer");
        file.AppendLine("{");

        for (var index = 0; index < ordered.Length; index++)
        {
            if (index > 0)
            {
                file.AppendLine();
            }

            AppendEncode(file, ordered[index]);
            file.AppendLine();
            AppendDecode(file, ordered[index], decodeNames[index]);
        }

        file.AppendLine("}");

        return file.Build();
    }

    private static void AppendEncode(GeneratedFile file, CallbackDataDeclaration payload)
    {
        file.Append("    internal static string Encode(global::");
        file.Append(payload.TypeName);
        file.AppendLine(" value)");
        file.AppendLine("    {");
        file.AppendLine("        global::System.ArgumentNullException.ThrowIfNull(value);");
        file.AppendLine();
        file.AppendLine("        var buffer = new global::System.Buffers.ArrayBufferWriter<byte>();");
        file.AppendLine();
        file.AppendLine("        using (var writer = new global::System.Text.Json.Utf8JsonWriter(buffer))");
        file.AppendLine("        {");
        file.AppendLine("            writer.WriteStartObject();");
        file.Append("            writer.WriteNumber(\"v\", ");
        file.Append(payload.Version.ToString(CultureInfo.InvariantCulture));
        file.AppendLine(");");

        foreach (var member in payload.Shape.Members.Items)
        {
            file.Append("            ");
            file.Append(CreateMemberWrite(member));
            file.AppendLine();
        }

        file.AppendLine("            writer.WriteEndObject();");
        file.AppendLine("        }");
        file.AppendLine();
        file.AppendLine(
            "        if (buffer.WrittenCount > global::Trivium.Exceptions.CallbackDataTooLargeException.MaxEncodedBytes)");
        file.AppendLine("        {");
        file.AppendLine(
            "            throw new global::Trivium.Exceptions.CallbackDataTooLargeException(buffer.WrittenCount);");
        file.AppendLine("        }");
        file.AppendLine();
        file.AppendLine("        return global::System.Text.Encoding.UTF8.GetString(buffer.WrittenSpan);");
        file.AppendLine("    }");
    }

    private static void AppendDecode(
        GeneratedFile file,
        CallbackDataDeclaration payload,
        string methodName)
    {
        file.Append("    internal static global::Trivium.Routing.CallbackDataDecodeResult<global::");
        file.Append(payload.TypeName);
        file.Append("> ");
        file.Append(methodName);
        file.AppendLine("(string data)");
        file.AppendLine("    {");
        file.AppendLine("        if (global::System.String.IsNullOrEmpty(data))");
        file.AppendLine("        {");
        AppendReturn(file, Malformed, 12);
        file.AppendLine("        }");
        file.AppendLine();
        file.AppendLine("        try");
        file.AppendLine("        {");
        file.AppendLine("            using var document = global::System.Text.Json.JsonDocument.Parse(data);");
        file.AppendLine("            var root = document.RootElement;");
        file.AppendLine();
        file.AppendLine("            if (root.ValueKind is not global::System.Text.Json.JsonValueKind.Object");
        file.AppendLine("                || !root.TryGetProperty(\"v\", out var versionElement)");
        file.AppendLine("                || !versionElement.TryGetInt32(out var version))");
        file.AppendLine("            {");
        AppendReturn(file, Malformed, 16);
        file.AppendLine("            }");
        file.AppendLine();
        file.Append("            if (version != ");
        file.Append(payload.Version.ToString(CultureInfo.InvariantCulture));
        file.AppendLine(")");
        file.AppendLine("            {");
        AppendReturn(file, UnsupportedVersion, 16);
        file.AppendLine("            }");

        var members = payload.Shape.Members.Items;

        for (var index = 0; index < members.Length; index++)
        {
            file.AppendLine();
            AppendMemberRead(file, members[index], index);
        }

        file.AppendLine();
        file.Append("            var payload = new global::");
        file.Append(payload.TypeName);

        if (payload.Shape.UsesPrimaryConstructor)
        {
            file.Append("(");

            for (var index = 0; index < members.Length; index++)
            {
                if (index > 0)
                {
                    file.Append(", ");
                }

                file.Append("value");
                file.Append(index.ToString(CultureInfo.InvariantCulture));
            }

            file.AppendLine(");");
        }
        else
        {
            file.AppendLine();
            file.AppendLine("            {");

            for (var index = 0; index < members.Length; index++)
            {
                file.Append("                ");
                file.Append(members[index].Name);
                file.Append(" = value");
                file.Append(index.ToString(CultureInfo.InvariantCulture));
                file.AppendLine(",");
            }

            file.AppendLine("            };");
        }

        file.AppendLine();
        file.AppendLine("            return new(payload, global::Trivium.Routing.CallbackDataDecodeFailure.None);");
        file.AppendLine("        }");
        file.AppendLine("        catch (global::System.Text.Json.JsonException)");
        file.AppendLine("        {");
        AppendReturn(file, Malformed, 12);
        file.AppendLine("        }");
        file.AppendLine("    }");
    }

    private static void AppendMemberRead(
        GeneratedFile file,
        CallbackDataMemberDeclaration member,
        int index)
    {
        var key = SymbolDisplay.FormatLiteral(member.Key, quote: true);
        var item = "item" + index.ToString(CultureInfo.InvariantCulture);
        var value = "value" + index.ToString(CultureInfo.InvariantCulture);

        switch (member.Kind)
        {
            case CallbackDataMemberKind.String:
            {
                AppendStringRead(file, key, item, value, member.IsNullable);
                return;
            }

            case CallbackDataMemberKind.Boolean:
            {
                AppendBooleanRead(file, key, item, value);
                return;
            }

            case CallbackDataMemberKind.Enum:
            {
                AppendEnumRead(file, member, key, item, value, index);
                return;
            }

            case CallbackDataMemberKind.SByte:
            case CallbackDataMemberKind.Byte:
            case CallbackDataMemberKind.Int16:
            case CallbackDataMemberKind.UInt16:
            case CallbackDataMemberKind.Int32:
            case CallbackDataMemberKind.UInt32:
            case CallbackDataMemberKind.Int64:
            case CallbackDataMemberKind.UInt64:
            {
                AppendNumberRead(file, member.Kind, key, item, value);
                return;
            }

            default:
            {
                throw new ArgumentOutOfRangeException(
                    nameof(member),
                    member.Kind,
                    "Unsupported callback-data member kind.");
            }
        }
    }

    private static void AppendStringRead(
        GeneratedFile file,
        string key,
        string item,
        string value,
        bool isNullable)
    {
        if (isNullable)
        {
            file.Append("            global::System.String? ");
            file.Append(value);
            file.AppendLine(" = null;");
            file.AppendLine();
            file.Append("            if (root.TryGetProperty(");
            file.Append(key);
            file.Append(", out var ");
            file.Append(item);
            file.AppendLine("))");
            file.AppendLine("            {");
            file.Append("                if (");
            file.Append(item);
            file.AppendLine(".ValueKind is not (global::System.Text.Json.JsonValueKind.String");
            file.AppendLine("                    or global::System.Text.Json.JsonValueKind.Null))");
            file.AppendLine("                {");
            AppendReturn(file, Malformed, 20);
            file.AppendLine("                }");
            file.AppendLine();
            file.Append("                ");
            file.Append(value);
            file.Append(" = ");
            file.Append(item);
            file.AppendLine(".GetString();");
            file.AppendLine("            }");

            return;
        }

        file.Append("            if (!root.TryGetProperty(");
        file.Append(key);
        file.Append(", out var ");
        file.Append(item);
        file.AppendLine(")");
        file.Append("                || ");
        file.Append(item);
        file.AppendLine(".ValueKind is not global::System.Text.Json.JsonValueKind.String)");
        file.AppendLine("            {");
        AppendReturn(file, Malformed, 16);
        file.AppendLine("            }");
        file.AppendLine();
        file.Append("            var ");
        file.Append(value);
        file.Append(" = ");
        file.Append(item);
        file.AppendLine(".GetString()!;");
    }

    private static void AppendBooleanRead(GeneratedFile file, string key, string item, string value)
    {
        file.Append("            var ");
        file.Append(value);
        file.AppendLine(" = false;");
        file.AppendLine();
        file.Append("            if (root.TryGetProperty(");
        file.Append(key);
        file.Append(", out var ");
        file.Append(item);
        file.AppendLine("))");
        file.AppendLine("            {");
        file.Append("                if (");
        file.Append(item);
        file.Append(".ValueKind is not (global::System.Text.Json.JsonValueKind.True");
        file.AppendLine();
        file.AppendLine("                    or global::System.Text.Json.JsonValueKind.False))");
        file.AppendLine("                {");
        AppendReturn(file, Malformed, 20);
        file.AppendLine("                }");
        file.AppendLine();
        file.Append("                ");
        file.Append(value);
        file.Append(" = ");
        file.Append(item);
        file.AppendLine(".GetBoolean();");
        file.AppendLine("            }");
    }

    private static void AppendEnumRead(
        GeneratedFile file,
        CallbackDataMemberDeclaration member,
        string key,
        string item,
        string value,
        int index)
    {
        var raw = "raw" + index.ToString(CultureInfo.InvariantCulture);

        file.Append("            var ");
        file.Append(value);
        file.Append(" = default(");
        file.Append(member.TypeName);
        file.AppendLine(");");
        file.AppendLine();
        file.Append("            if (root.TryGetProperty(");
        file.Append(key);
        file.Append(", out var ");
        file.Append(item);
        file.AppendLine("))");
        file.AppendLine("            {");
        file.Append("                if (!");
        file.Append(item);
        file.Append(".");
        file.Append(GetTryGetMethod(member.UnderlyingKind));
        file.Append("(out var ");
        file.Append(raw);
        file.AppendLine("))");
        file.AppendLine("                {");
        AppendReturn(file, Malformed, 20);
        file.AppendLine("                }");
        file.AppendLine();
        file.Append("                ");
        file.Append(value);
        file.Append(" = (");
        file.Append(member.TypeName);
        file.Append(")");
        file.Append(raw);
        file.AppendLine(";");
        file.AppendLine("            }");
    }

    private static void AppendNumberRead(
        GeneratedFile file,
        CallbackDataMemberKind kind,
        string key,
        string item,
        string value)
    {
        file.Append("            var ");
        file.Append(value);
        file.Append(" = ");
        file.Append(GetZeroLiteral(kind));
        file.AppendLine(";");
        file.AppendLine();
        file.Append("            if (root.TryGetProperty(");
        file.Append(key);
        file.Append(", out var ");
        file.Append(item);
        file.Append(") && !");
        file.Append(item);
        file.Append(".");
        file.Append(GetTryGetMethod(kind));
        file.Append("(out ");
        file.Append(value);
        file.AppendLine("))");
        file.AppendLine("            {");
        AppendReturn(file, Malformed, 16);
        file.AppendLine("            }");
    }

    private static void AppendReturn(GeneratedFile file, string expression, int indent)
    {
        file.Append(new string(' ', indent));
        file.Append("return ");
        file.Append(expression);
        file.AppendLine(";");
    }

    private static string GetZeroLiteral(CallbackDataMemberKind kind)
    {
        return kind switch
        {
            CallbackDataMemberKind.SByte => "(sbyte)0",
            CallbackDataMemberKind.Byte => "(byte)0",
            CallbackDataMemberKind.Int16 => "(short)0",
            CallbackDataMemberKind.UInt16 => "(ushort)0",
            CallbackDataMemberKind.UInt32 => "0u",
            CallbackDataMemberKind.Int64 => "0L",
            CallbackDataMemberKind.UInt64 => "0UL",
            _ => "0"
        };
    }

    private static string GetTryGetMethod(CallbackDataMemberKind kind)
    {
        return kind switch
        {
            CallbackDataMemberKind.SByte => "TryGetSByte",
            CallbackDataMemberKind.Byte => "TryGetByte",
            CallbackDataMemberKind.Int16 => "TryGetInt16",
            CallbackDataMemberKind.UInt16 => "TryGetUInt16",
            CallbackDataMemberKind.UInt32 => "TryGetUInt32",
            CallbackDataMemberKind.Int64 => "TryGetInt64",
            CallbackDataMemberKind.UInt64 => "TryGetUInt64",
            _ => "TryGetInt32"
        };
    }

    private static string[] CreateDecodeNames(CallbackDataDeclaration[] payloads)
    {
        var simpleNames = payloads
            .Select(static payload => GetSimpleName(payload.TypeName))
            .ToArray();

        var duplicates = new HashSet<string>(
            simpleNames
                .GroupBy(static name => name, StringComparer.Ordinal)
                .Where(static group => group.Count() > 1)
                .Select(static group => group.Key),
            StringComparer.Ordinal);

        var names = new string[payloads.Length];

        for (var index = 0; index < payloads.Length; index++)
        {
            var simple = simpleNames[index];

            names[index] = duplicates.Contains(simple)
                ? "TryDecode" + simple + "_" + CreateHashSuffix(payloads[index].TypeName)
                : "TryDecode" + simple;
        }

        return names;
    }

    private static string GetSimpleName(string typeName)
    {
        var separator = typeName.LastIndexOf('.');

        return separator < 0 ? typeName : typeName.Substring(separator + 1);
    }

    private static string CreateHashSuffix(string value)
    {
        var hash = 2166136261u;

        foreach (var character in value)
        {
            hash ^= character;
            hash *= 16777619u;
        }

        const string digits = "0123456789abcdefghijklmnopqrstuvwxyz";
        var builder = new StringBuilder();

        for (var index = 0; index < 4; index++)
        {
            builder.Append(digits[(int)(hash % 36)]);
            hash /= 36u;
        }

        return builder.ToString();
    }

    private static string CreateMemberWrite(CallbackDataMemberDeclaration member)
    {
        var key = SymbolDisplay.FormatLiteral(member.Key, quote: true);
        var access = "value." + member.Name;

        return member.Kind switch
        {
            CallbackDataMemberKind.String => $"writer.WriteString({key}, {access});",
            CallbackDataMemberKind.Boolean => $"writer.WriteBoolean({key}, {access});",
            CallbackDataMemberKind.SByte
                or CallbackDataMemberKind.Byte
                or CallbackDataMemberKind.Int16
                or CallbackDataMemberKind.UInt16 => $"writer.WriteNumber({key}, (int){access});",
            CallbackDataMemberKind.Int32
                or CallbackDataMemberKind.Int64
                or CallbackDataMemberKind.UInt32
                or CallbackDataMemberKind.UInt64 => $"writer.WriteNumber({key}, {access});",
            CallbackDataMemberKind.Enum => CreateEnumWrite(key, access, member.UnderlyingKind),
            _ => $"writer.WriteNull({key});"
        };
    }

    private static string CreateEnumWrite(
        string key,
        string access,
        CallbackDataMemberKind underlyingKind)
    {
        var cast = underlyingKind is CallbackDataMemberKind.UInt32 or CallbackDataMemberKind.UInt64
            ? "ulong"
            : "long";

        return $"writer.WriteNumber({key}, ({cast}){access});";
    }
}
