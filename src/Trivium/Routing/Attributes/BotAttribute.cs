namespace Trivium.Routing.Attributes;

/// <summary>
/// Scopes the routes declared by a handler method, or every handler in a class, to one bot. A bot name matches the name
/// the application registers the bot under; a route without the attribute serves every bot.
/// </summary>
/// <remarks>
/// A method-level <c>[Bot]</c> list replaces the class-level list for that method; a method without one inherits the
/// class scope, and neither means every bot. Multiple attributes on one method or class add names to that scope.
/// </remarks>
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
