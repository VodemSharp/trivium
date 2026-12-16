using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Text;

namespace Trivium.Routing;

/// <summary>
/// The text after a matched literal: the trimmed raw tail plus its whitespace-separated tokens, with double quotes
/// keeping a token together and a backslash escaping the next character.
/// </summary>
public sealed class CommandArguments
{
    private readonly string[] _values;

    /// <summary>Gets the arguments that carry no text.</summary>
    public static CommandArguments Empty { get; } = new(string.Empty, []);

    /// <summary>Gets the trimmed raw tail as received.</summary>
    public string Raw { get; }

    /// <summary>Gets the parsed tokens in the order they appeared.</summary>
    public IReadOnlyList<string> Values => _values;

    /// <summary>Gets the number of parsed tokens.</summary>
    public int Count => _values.Length;

    /// <summary>Gets a value indicating whether the tail carried no tokens.</summary>
    public bool IsEmpty => _values.Length == 0;

    /// <summary>Gets the token at the given position.</summary>
    /// <param name="index">The zero-based position.</param>
    /// <returns>The token.</returns>
    public string this[int index] => _values[index];

    private CommandArguments(string raw, string[] values)
    {
        Raw = raw;
        _values = values;
    }

    /// <summary>Parses a raw tail into tokens.</summary>
    /// <param name="raw">The tail text, or <see langword="null"/> when there is none.</param>
    /// <returns>The parsed arguments, or <see cref="Empty"/> when the tail is null, empty or whitespace.</returns>
    public static CommandArguments Parse(string? raw)
    {
        if (string.IsNullOrWhiteSpace(raw))
        {
            return Empty;
        }

        var trimmed = raw.Trim();
        var values = new List<string>();
        var current = new StringBuilder();
        var quoted = false;
        var open = false;

        for (var index = 0; index < trimmed.Length; index++)
        {
            var character = trimmed[index];

            switch (character)
            {
                case '"':
                {
                    quoted = !quoted;
                    open = true;
                    break;
                }

                case '\\' when index + 1 < trimmed.Length:
                {
                    current.Append(trimmed[++index]);
                    open = true;
                    break;
                }

                default:
                {
                    var isSeparator = !quoted && char.IsWhiteSpace(character);

                    if (!isSeparator)
                    {
                        current.Append(character);
                        open = true;
                        break;
                    }

                    if (open)
                    {
                        values.Add(current.ToString());
                        current.Clear();
                        open = false;
                    }

                    break;
                }
            }
        }

        if (open)
        {
            values.Add(current.ToString());
        }

        return new CommandArguments(trimmed, [.. values]);
    }

    /// <summary>Tries to read a token as an invariant-culture value.</summary>
    /// <typeparam name="T">A parsable value type such as <see cref="int"/> or <see cref="Guid"/>.</typeparam>
    /// <param name="index">The zero-based position of the token.</param>
    /// <param name="value">The parsed value when the method returns <see langword="true"/>.</param>
    /// <returns><see langword="true"/> when the position exists and the token parses.</returns>
    public bool TryGet<T>(int index, [MaybeNullWhen(false)] out T value)
        where T : IParsable<T>
    {
        if (index >= 0
            && index < _values.Length
            && T.TryParse(_values[index], CultureInfo.InvariantCulture, out var parsed))
        {
            value = parsed;

            return true;
        }

        value = default;

        return false;
    }
}
