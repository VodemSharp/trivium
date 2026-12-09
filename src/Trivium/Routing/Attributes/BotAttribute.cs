namespace Trivium.Routing.Attributes;

/// <summary>
/// Scopes the routes declared by a handler method, or every handler in a class, to one bot. A bot name matches the name
/// the application registers the bot under; a route without the attribute serves every bot.
/// </summary>
[AttributeUsage(AttributeTargets.Class | AttributeTargets.Method, AllowMultiple = true)]
public sealed class BotAttribute : Attribute
{
    /// <summary>Initializes the attribute.</summary>
    /// <param name="name">The bot name, as registered with <c>AddBot</c>.</param>
    /// <exception cref="ArgumentNullException">
    /// Thrown when <paramref name="name"/> is <see langword="null"/>.
    /// </exception>
    public BotAttribute(string name)
    {
        ArgumentNullException.ThrowIfNull(name);

        Name = name;
    }

    /// <summary>Gets the bot name.</summary>
    public string Name { get; }
}
