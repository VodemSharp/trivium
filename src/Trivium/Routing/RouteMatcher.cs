using System.Diagnostics.CodeAnalysis;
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
    private readonly string? _botName;
    private readonly string[] _botUsernameAliases;

    /// <summary>Initializes a matcher for one bot.</summary>
    /// <param name="table">The table to match against.</param>
    /// <param name="botName">
    /// The bot name route scopes are matched against, or <see langword="null"/> when the caller has none. Routes scoped
    /// to a bot only match when their scope contains this name.
    /// </param>
    /// <param name="botUsername">
    /// This bot's canonical username without the leading <c>@</c>, used to normalize <c>/command@bot</c>. When it and
    /// every alias are <see langword="null"/>, a mentioned command is treated as addressed to another bot.
    /// </param>
    /// <param name="botUsernameAliases">
    /// Additional usernames accepted for <c>/command@username</c> normalization, such as the previous username during a
    /// rename, or <see langword="null"/> when there are none.
    /// </param>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="table"/> is <see langword="null"/>.</exception>
    public RouteMatcher(
        TriviumRouteTable table,
        string? botName = null,
        string? botUsername = null,
        IReadOnlyList<string>? botUsernameAliases = null)
    {
        ArgumentNullException.ThrowIfNull(table);

        _table = table;
        _botName = botName;
        _botUsername = botUsername;
        _botUsernameAliases = botUsernameAliases is null ? [] : [.. botUsernameAliases];
    }

    /// <summary>Matches the text that belongs to an update kind.</summary>
    /// <param name="kind">
    /// The update kind. <see cref="UpdateKind.Unknown"/> matches only the fallback route, when one is scoped to this
    /// bot.
    /// </param>
    /// <param name="text">The command or path text of the update, or <see langword="null"/> when it carries none.</param>
    /// <returns>The match, or <see langword="null"/> when nothing applies.</returns>
    public RouteMatch? Match(UpdateKind kind, string? text)
    {
        if (kind == UpdateKind.Unknown)
        {
            return GetFallbackMatch();
        }

        if (!TryNormalizeMention(kind, text, out var normalizedText))
        {
            return null;
        }

        if (TryFindExact(kind, normalizedText, out var exact))
        {
            return exact;
        }

        if (normalizedText is not null)
        {
            var candidates = kind == UpdateKind.CallbackQuery
                ? _table.FindCallbackTemplates(CountSegments(normalizedText, isColonSeparated: true))
                : _table.FindTemplates(kind);

            for (var candidateIndex = 0; candidateIndex < candidates.Length; candidateIndex++)
            {
                var route = candidates[candidateIndex];

                if (!route.AppliesTo(_botName)
                    || !TryMatchTemplate(route.Pattern, normalizedText, out var match))
                {
                    continue;
                }

                var quality = match.Exact ? RouteMatchQuality.Exact : RouteMatchQuality.Prefix;

                return new RouteMatch(
                    route,
                    CommandArguments.Parse(match.Arguments),
                    RouteParameters.Create(route.Pattern.Parameters, match.Captures),
                    quality);
            }
        }

        if (_table.TryFindDefault(kind, _botName, out var defaultRoute))
        {
            return new RouteMatch(
                defaultRoute,
                CommandArguments.Empty,
                RouteParameters.Empty,
                RouteMatchQuality.Default);
        }

        return GetFallbackMatch();
    }

    private RouteMatch? GetFallbackMatch()
    {
        var fallback = _table.FindFallback(_botName);

        return fallback is null
            ? null
            : new RouteMatch(fallback, CommandArguments.Empty, RouteParameters.Empty, RouteMatchQuality.Fallback);
    }

    private bool TryFindExact(UpdateKind kind, string? text, [MaybeNullWhen(false)] out RouteMatch match)
    {
        if (text is null
            || !IsCanonical(text, kind == UpdateKind.CallbackQuery)
            || !_table.TryFindExact(kind, text, _botName, out var route))
        {
            match = null;

            return false;
        }

        match = new RouteMatch(
            route,
            CommandArguments.Empty,
            RouteParameters.Empty,
            RouteMatchQuality.Exact);

        return true;
    }

    private static bool IsCanonical(string text, bool isColonSeparated)
    {
        if (isColonSeparated)
        {
            return true;
        }

        var previous = true;

        for (var index = 0; index < text.Length; index++)
        {
            var character = text[index];
            var whitespace = char.IsWhiteSpace(character);

            if (whitespace && (character != ' ' || previous))
            {
                return false;
            }

            previous = whitespace;
        }

        return !previous;
    }

    private bool TryNormalizeMention(UpdateKind kind, string? text, out string? normalized)
    {
        normalized = text;

        if (string.IsNullOrEmpty(text) || text[0] != '/' || !kind.IsMessageKind())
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

        if (!AcceptsUsername(token[(at + 1)..]))
        {
            return false;
        }

        normalized = string.Concat(token[..at], text[token.Length..]);

        return true;
    }

    private bool AcceptsUsername(string candidate)
    {
        if (_botUsername is not null
            && string.Equals(candidate, _botUsername, StringComparison.OrdinalIgnoreCase))
        {
            return true;
        }

        return _botUsernameAliases.Any(
            alias => string.Equals(candidate, alias, StringComparison.OrdinalIgnoreCase));
    }

    private static bool TryMatchTemplate(RoutePattern pattern, string text, out RouteTemplateMatch match)
    {
        match = default;

        var segments = pattern.Segments;
        var isColonSeparated = pattern.IsColonSeparated;
        var count = CountSegments(text, isColonSeparated);

        if (isColonSeparated ? count != segments.Length : count < segments.Length)
        {
            return false;
        }

        var comparison = pattern.IgnoreCase ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal;
        var index = 0;
        var consumed = 0;

        for (var segmentIndex = 0; segmentIndex < segments.Length; segmentIndex++)
        {
            var segment = segments[segmentIndex];

            if (!TryReadSegment(text, ref index, isColonSeparated, out var start, out var length))
            {
                return false;
            }

            if (segment.IsParameter)
            {
                if (length == 0)
                {
                    return false;
                }
            }
            else if (!text.AsSpan(start, length).Equals(segment.Literal, comparison))
            {
                return false;
            }

            consumed = start + length;
        }

        var captures = CaptureSegments(pattern, text, isColonSeparated);

        if (isColonSeparated)
        {
            match = new RouteTemplateMatch(captures.Length == 0, captures, string.Empty);

            return true;
        }

        var arguments = text[consumed..].Trim();

        match = new RouteTemplateMatch(captures.Length == 0 && arguments.Length == 0, captures, arguments);

        return true;
    }

    private static string[] CaptureSegments(RoutePattern pattern, string text, bool isColonSeparated)
    {
        if (pattern.Parameters.Length == 0)
        {
            return [];
        }

        var captures = new string[pattern.Parameters.Length];
        var captureIndex = 0;
        var index = 0;

        var segments = pattern.Segments;

        for (var segmentIndex = 0; segmentIndex < segments.Length; segmentIndex++)
        {
            var segment = segments[segmentIndex];

            _ = TryReadSegment(text, ref index, isColonSeparated, out var start, out var length);

            if (segment.IsParameter)
            {
                captures[captureIndex++] = text.Substring(start, length);
            }
        }

        return captures;
    }

    private static int CountSegments(string text, bool isColonSeparated)
    {
        if (isColonSeparated)
        {
            var separators = 1;

            for (var index = 0; index < text.Length; index++)
            {
                if (text[index] == ':')
                {
                    separators++;
                }
            }

            return separators;
        }

        var segments = 0;
        var open = false;

        for (var index = 0; index < text.Length; index++)
        {
            if (char.IsWhiteSpace(text[index]))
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

    private static bool TryReadSegment(
        string text,
        ref int index,
        bool isColonSeparated,
        out int start,
        out int length)
    {
        start = 0;
        length = 0;

        if (isColonSeparated)
        {
            if (index > text.Length)
            {
                return false;
            }

            start = index;
            var separator = text.IndexOf(':', index);
            length = (separator < 0 ? text.Length : separator) - index;
            index = separator < 0 ? text.Length + 1 : separator + 1;

            return true;
        }

        while (index < text.Length && char.IsWhiteSpace(text[index]))
        {
            index++;
        }

        if (index >= text.Length)
        {
            return false;
        }

        start = index;

        while (index < text.Length && !char.IsWhiteSpace(text[index]))
        {
            index++;
        }

        length = index - start;

        return true;
    }

}
