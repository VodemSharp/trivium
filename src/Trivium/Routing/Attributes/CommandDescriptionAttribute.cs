namespace Trivium.Routing.Attributes;

/// <summary>
/// Declares a command description for the command routes on a handler method. Use one attribute without
/// <see cref="Language"/> for the default description and additional attributes with <see cref="Language"/> for
/// localized descriptions. A hidden command needs no description.
/// </summary>
[AttributeUsage(AttributeTargets.Method, AllowMultiple = true)]
public sealed class CommandDescriptionAttribute : Attribute
{
    /// <summary>Gets the command description or fallback text.</summary>
    public string Description { get; }

    /// <summary>
    /// Gets the two-letter ISO 639-1 language code of the description, or <see langword="null"/> for the default
    /// language.
    /// </summary>
    public string? Language
    {
        get;
        init
        {
            if (value is null)
            {
                field = null;

                return;
            }

            var normalized = value.Trim();

            if (normalized.Length is not 2 || !normalized.All(char.IsAsciiLetter))
            {
                throw new ArgumentException(
                    $"The language '{value}' is not a two-letter ISO 639-1 code.",
                    nameof(Language));
            }

            field = normalized.ToLowerInvariant();
        }
    }

    /// <summary>Initializes a command description.</summary>
    /// <param name="description">The command description or fallback text.</param>
    /// <exception cref="ArgumentException">
    /// Thrown when <paramref name="description"/> is empty or whitespace.
    /// </exception>
    /// <exception cref="ArgumentNullException">
    /// Thrown when <paramref name="description"/> is <see langword="null"/>.
    /// </exception>
    public CommandDescriptionAttribute(string description)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(description);

        Description = description;
    }
}
