using System.Collections.Immutable;
using System.Text;
using Trivium.Generators.Handlers;

namespace Trivium.Generators.Emission;

/// <summary>
/// Resolves the <c>TryDecode…</c> method each payload gets. The serializer emits the methods and the invoker calls
/// them, so both resolve the names here; a simple-name collision adds a short hash suffix.
/// </summary>
internal static class CallbackDataDecodeNameFactory
{
    internal static Dictionary<string, string> Create(ImmutableArray<CallbackDataDeclaration> payloads)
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

        var names = new Dictionary<string, string>(payloads.Length, StringComparer.Ordinal);

        for (var index = 0; index < payloads.Length; index++)
        {
            var simple = simpleNames[index];

            names[payloads[index].TypeName] = duplicates.Contains(simple)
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
}
