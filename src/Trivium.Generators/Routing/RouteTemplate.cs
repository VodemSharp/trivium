using System.Collections.Immutable;

namespace Trivium.Generators.Routing;

/// <summary>
/// The generator's copy of the route-template rules: the kernel parses templates at runtime, and the generator has to
/// reach the same verdict at build time without referencing the kernel. The parsing, overlap and validation messages
/// mirror <c>Trivium.Routing.RoutePattern</c> and <c>TriviumRouteTable</c>; changing one side means changing the other
/// and adding a case to <c>RouteTemplateTests</c>, the contract between the copies.
/// </summary>
internal sealed class RouteTemplate
{
    private readonly ImmutableArray<RouteTemplateSegment> _segments;
    private readonly bool _ignoreCase;
    private readonly string _canonicalText;

    private RouteTemplate(ImmutableArray<RouteTemplateSegment> segments, bool ignoreCase, bool isColonSeparated)
    {
        _segments = segments;
        _ignoreCase = ignoreCase;
        _canonicalText = string.Join(
            isColonSeparated ? ":" : " ",
            segments.Select(static segment => segment.Literal ?? string.Empty));
    }

    internal static bool TryCreate(
        string text,
        bool ignoreCase,
        bool isColonSeparated,
        out RouteTemplate? template,
        out string? error)
    {
        template = null;
        error = null;

        if (string.IsNullOrWhiteSpace(text))
        {
            error = "A route template must not be empty.";

            return false;
        }

        var parts = isColonSeparated
            ? text.Split(':')
            : text.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);

        var names = new HashSet<string>(StringComparer.Ordinal);
        var segments = ImmutableArray.CreateBuilder<RouteTemplateSegment>(parts.Length);

        foreach (var part in parts)
        {
            if (part.Length == 0)
            {
                error = $"The route template '{text}' has an empty segment.";

                return false;
            }

            if (part[0] == '{' && part[part.Length - 1] == '}')
            {
                var name = part.Substring(1, part.Length - 2);

                if (!IsParameterName(name))
                {
                    error = $"The route template '{text}' has an invalid parameter name '{name}'.";

                    return false;
                }

                if (!names.Add(name))
                {
                    error = $"The route template '{text}' captures '{name}' more than once.";

                    return false;
                }

                segments.Add(new RouteTemplateSegment(null));

                continue;
            }

            if (part.IndexOf('{') >= 0 || part.IndexOf('}') >= 0)
            {
                error = $"The route template '{text}' has a capture that does not occupy a whole segment.";

                return false;
            }

            segments.Add(new RouteTemplateSegment(part));
        }

        if (!segments.Any(static segment => segment.IsLiteral))
        {
            error = $"The route template '{text}' needs at least one literal segment.";

            return false;
        }

        template = new RouteTemplate(segments.ToImmutable(), ignoreCase, isColonSeparated);

        return true;
    }

    /// <summary>Gets a value indicating whether the template captures at least one segment.</summary>
    internal bool HasCaptures
    {
        get
        {
            return _segments.Any(static segment => !segment.IsLiteral);
        }
    }

    /// <summary>Whether the two templates can match the same text with equal specificity.</summary>
    internal bool Overlaps(RouteTemplate other)
    {
        if (_segments.Length == 0 || _segments.Length != other._segments.Length)
        {
            return false;
        }

        if (_segments.Count(static segment => segment.IsLiteral)
            != other._segments.Count(static segment => segment.IsLiteral))
        {
            return false;
        }

        var comparison = _ignoreCase || other._ignoreCase
            ? StringComparison.OrdinalIgnoreCase
            : StringComparison.Ordinal;

        for (var index = 0; index < _segments.Length; index++)
        {
            var left = _segments[index];
            var right = other._segments[index];

            if (left.IsParameter || right.IsParameter)
            {
                continue;
            }

            if (!string.Equals(left.Literal, right.Literal, comparison))
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>Whether the two templates are the same key: the same canonical template and case handling.</summary>
    internal bool IsSameKey(RouteTemplate other)
    {
        return _ignoreCase == other._ignoreCase
            && string.Equals(_canonicalText, other._canonicalText, StringComparison.Ordinal);
    }

    private static bool IsParameterName(string name)
    {
        return name.Length > 0
            && name.All(static character => char.IsLetterOrDigit(character) || character == '_');
    }
}
