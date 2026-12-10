using System.Collections.Immutable;
using System.Globalization;
using Microsoft.CodeAnalysis.CSharp;
using Trivium.Generators.Handlers;

namespace Trivium.Generators.Emission;

/// <summary>
/// Emits the compact callback-data encoder. Each payload gets its own <c>Encode</c> overload that writes the version
/// field, the name-derived keys, and enforces Telegram's 64-byte limit before the value leaves the application.
/// </summary>
internal static class CallbackDataSerializerEmitter
{
    internal const string HintName = "TriviumCallbackDataSerializer.g.cs";

    internal static string Emit(ImmutableArray<CallbackDataDeclaration> payloads)
    {
        var ordered = payloads
            .OrderBy(static payload => payload.TypeName, StringComparer.Ordinal)
            .ToArray();

        var file = new GeneratedFile();

        file.AppendLine(
            "/// <summary>The compact callback-data encoder generated from the [CallbackData] payloads.</summary>");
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

        foreach (var member in payload.Members.Items)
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
