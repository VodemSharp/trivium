using Trivium.Updates;

namespace Trivium.Routing;

/// <summary>
/// Matches update text against a table using the documented precedence: an exact template, then the most specific
/// template that still matches, then the kind's default route, then the fallback.
/// </summary>
public sealed class RouteMatcher
{
    private readonly TriviumRouteTable _table;
    private readonly string? _botUsername;

    /// <summary>Initializes a matcher for one bot.</summary>
    /// <param name="table">The table to match against.</param>
    /// <param name="botUsername">
    /// This bot's username without the leading <c>@</c>, used to normalize <c>/command@bot</c>. When it is
    /// <see langword="null"/>, a mentioned command is treated as addressed to another bot.
    /// </param>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="table"/> is <see langword="null"/>.</exception>
    public RouteMatcher(TriviumRouteTable table, string? botUsername = null)
    {
        ArgumentNullException.ThrowIfNull(table);

        _table = table;
        _botUsername = botUsername;
    }

    /// <summary>Matches the text that belongs to an update kind.</summary>
    /// <param name="kind">The update kind; <see cref="UpdateKind.Unknown"/> never matches.</param>
    /// <param name="text">The command or path text of the update, or <see langword="null"/> when it carries none.</param>
    /// <param name="caption">The message caption, used only by routes whose text source reaches for it.</param>
    /// <returns>The match, or <see langword="null"/> when nothing applies.</returns>
    public RouteMatch? Match(UpdateKind kind, string? text, string? caption = null)
    {
        if (kind == UpdateKind.Unknown)
        {
            return null;
        }

        if (!TryNormalize(kind, text, out var normalizedText))
        {
            return null;
        }

        Candidate? best = null;

        foreach (var route in _table.Snapshot)
        {
            if (route.Pattern is not { } pattern || route.RouteKind != kind)
            {
                continue;
            }

            var source = SourceFor(route, normalizedText, caption);

            if (source is null || !TryMatchTemplate(pattern, source, out var candidate))
            {
                continue;
            }

            var current = new Candidate(route, pattern, candidate);

            if (best is not null && !Outranks(current, best.Value))
            {
                continue;
            }

            best = current;
        }

        if (best is { } winner)
        {
            var quality = winner.Match.Exact ? RouteMatchQuality.Exact : RouteMatchQuality.Prefix;

            return new RouteMatch(
                winner.Route,
                CommandArguments.Parse(winner.Match.Arguments),
                RouteParameters.Create(winner.Pattern.Parameters, winner.Match.Captures),
                quality);
        }

        var defaultRoute = _table.FindDefault(kind);

        if (defaultRoute is not null)
        {
            return new RouteMatch(
                defaultRoute,
                CommandArguments.Empty,
                RouteParameters.Empty,
                RouteMatchQuality.Default);
        }

        var fallback = _table.Fallback;

        return fallback is null
            ? null
            : new RouteMatch(fallback, CommandArguments.Empty, RouteParameters.Empty, RouteMatchQuality.Fallback);
    }

    private bool TryNormalize(UpdateKind kind, string? text, out string? normalized)
    {
        normalized = text;

        if (string.IsNullOrEmpty(text) || text[0] != '/' || !MessageRoute.IsMessageKind(kind))
        {
            return true;
        }

        var space = text.AsSpan().IndexOfAny(" \t\n\r");
        var token = space < 0 ? text : text[..space];
        var at = token.IndexOf('@', StringComparison.Ordinal);

        if (at < 0)
        {
            return true;
        }

        if (_botUsername is null || !string.Equals(token[(at + 1)..], _botUsername, StringComparison.OrdinalIgnoreCase))
        {
            return false;
        }

        normalized = string.Concat(token[..at], text[token.Length..]);

        return true;
    }

    private static string? SourceFor(Route route, string? text, string? caption)
    {
        var textSource = route is MessageRoute messageRoute ? messageRoute.TextSource : RouteTextSource.Text;

        return textSource switch
        {
            RouteTextSource.Text => text,
            RouteTextSource.Caption => caption,
            _ => text ?? caption
        };
    }

    private static bool TryMatchTemplate(RoutePattern pattern, string source, out RouteTemplateMatch match)
    {
        match = default;

        var segments = pattern.Segments;
        var colon = pattern.IsColonSeparated;
        var count = SegmentCount(source, colon);

        if (colon ? count != segments.Length : count < segments.Length)
        {
            return false;
        }

        var captures = new string[pattern.Parameters.Length];
        var captureIndex = 0;
        var index = 0;
        var consumed = 0;
        var comparison = pattern.IgnoreCase ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal;

        foreach (var segment in segments)
        {
            if (!TryReadSegment(source, ref index, colon, out var start, out var length))
            {
                return false;
            }

            if (segment.IsParameter)
            {
                if (length == 0)
                {
                    return false;
                }

                captures[captureIndex++] = source.Substring(start, length);
            }
            else if (!source.AsSpan(start, length).Equals(segment.Literal, comparison))
            {
                return false;
            }

            consumed = start + length;
        }

        if (colon)
        {
            match = new RouteTemplateMatch(pattern.Parameters.Length == 0, captures, string.Empty);

            return true;
        }

        var arguments = source[consumed..].Trim();

        match = new RouteTemplateMatch(pattern.Parameters.Length == 0 && arguments.Length == 0, captures, arguments);

        return true;
    }

    private static int SegmentCount(string source, bool colon)
    {
        if (colon)
        {
            return 1 + source.Count(character => character == ':');
        }

        var segments = 0;
        var open = false;

        foreach (var character in source)
        {
            if (char.IsWhiteSpace(character))
            {
                open = false;
            }
            else if (!open)
            {
                segments++;
                open = true;
            }
        }

        return segments;
    }

    private static bool TryReadSegment(string source, ref int index, bool colon, out int start, out int length)
    {
        start = 0;
        length = 0;

        if (colon)
        {
            if (index > source.Length)
            {
                return false;
            }

            start = index;
            var separator = source.IndexOf(':', index);
            length = (separator < 0 ? source.Length : separator) - index;
            index = separator < 0 ? source.Length + 1 : separator + 1;

            return true;
        }

        while (index < source.Length && char.IsWhiteSpace(source[index]))
        {
            index++;
        }

        if (index >= source.Length)
        {
            return false;
        }

        start = index;

        while (index < source.Length && !char.IsWhiteSpace(source[index]))
        {
            index++;
        }

        length = index - start;

        return true;
    }

    private static bool Outranks(Candidate candidate, Candidate current)
    {
        if (candidate.Match.Exact != current.Match.Exact)
        {
            return candidate.Match.Exact;
        }

        if (candidate.Pattern.LiteralSegments != current.Pattern.LiteralSegments)
        {
            return candidate.Pattern.LiteralSegments > current.Pattern.LiteralSegments;
        }

        if (candidate.Pattern.LiteralCharacters != current.Pattern.LiteralCharacters)
        {
            return candidate.Pattern.LiteralCharacters > current.Pattern.LiteralCharacters;
        }

        if (candidate.Pattern.Segments.Length != current.Pattern.Segments.Length)
        {
            return candidate.Pattern.Segments.Length > current.Pattern.Segments.Length;
        }

        return candidate.Route.Id.Value < current.Route.Id.Value;
    }

    private readonly record struct Candidate(Route Route, RoutePattern Pattern, RouteTemplateMatch Match);
}
