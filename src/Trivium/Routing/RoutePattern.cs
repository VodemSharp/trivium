using System.Globalization;
using Trivium.Exceptions;

namespace Trivium.Routing;

/// <summary>The parsed form of a route template: its segments, its captures and the knobs matching needs.</summary>
/// <remarks>
/// The generator cannot reference the kernel, so it mirrors these parsing rules in
/// <c>Trivium.Generators/Routing/RouteTemplate.cs</c>. A change here needs the same change there, plus a case in
/// <c>RouteTemplateTests</c>.
/// </remarks>
internal sealed class RoutePattern
{
    private RoutePattern(
        string text,
        RouteSegment[] segments,
        string[] parameters,
        int literalSegments,
        int literalCharacters,
        bool ignoreCase,
        bool isColonSeparated)
    {
        Text = text;
        Segments = segments;
        Parameters = parameters;
        LiteralSegments = literalSegments;
        LiteralCharacters = literalCharacters;
        IgnoreCase = ignoreCase;
        IsColonSeparated = isColonSeparated;
    }

    internal string Text { get; }

    internal RouteSegment[] Segments { get; }

    internal string[] Parameters { get; }

    internal int LiteralSegments { get; }

    internal int LiteralCharacters { get; }

    internal bool IgnoreCase { get; }

    internal bool IsColonSeparated { get; }

    internal static RoutePattern Create(string text, bool ignoreCase, bool isColonSeparated)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            throw new TriviumRoutingException("A route template must not be empty.");
        }

        var parts = isColonSeparated
            ? text.Split(':')
            : text.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);

        var names = new HashSet<string>(StringComparer.Ordinal);
        var segments = parts.Select(part => ParseSegment(text, part, names)).ToArray();

        if (!segments.Any(static segment => segment.IsLiteral))
        {
            throw new TriviumRoutingException(
                string.Create(
                    CultureInfo.InvariantCulture,
                    $"The route template '{text}' needs at least one literal segment."));
        }

        var parameters = new List<string>();
        var literalSegments = 0;
        var literalCharacters = 0;

        foreach (var segment in segments)
        {
            if (segment.Parameter is { } parameter)
            {
                parameters.Add(parameter);
            }
            else if (segment.Literal is { } literal)
            {
                literalSegments++;
                literalCharacters += literal.Length;
            }
        }

        return new RoutePattern(
            text,
            segments,
            [.. parameters],
            literalSegments,
            literalCharacters,
            ignoreCase,
            isColonSeparated);
    }

    private static RouteSegment ParseSegment(string text, string part, HashSet<string> names)
    {
        if (part.Length == 0)
        {
            throw new TriviumRoutingException(
                string.Create(
                    CultureInfo.InvariantCulture,
                    $"The route template '{text}' has an empty segment."));
        }

        if (part[0] == '{' && part[^1] == '}')
        {
            var name = part[1..^1];

            if (!IsParameterName(name))
            {
                throw new TriviumRoutingException(
                    string.Create(
                        CultureInfo.InvariantCulture,
                        $"The route template '{text}' has an invalid parameter name '{name}'."));
            }

            if (!names.Add(name))
            {
                throw new TriviumRoutingException(
                    string.Create(
                        CultureInfo.InvariantCulture,
                        $"The route template '{text}' captures '{name}' more than once."));
            }

            return new RouteSegment(null, name);
        }

        if (part.Contains('{', StringComparison.Ordinal) || part.Contains('}', StringComparison.Ordinal))
        {
            throw new TriviumRoutingException(
                string.Create(
                    CultureInfo.InvariantCulture,
                    $"The route template '{text}' has a capture that does not occupy a whole segment."));
        }

        return new RouteSegment(part, null);
    }

    private static bool IsParameterName(string name)
    {
        return name.Length > 0
            && name.All(static character => char.IsLetterOrDigit(character) || character == '_');
    }
}
