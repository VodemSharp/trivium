namespace Trivium.Bots;

/// <summary>
/// Exposes the bot handling the current update to handlers and the scoped services they resolve. The dispatcher sets it
/// once per update scope before guards run; outside an update, <see cref="BotInfo"/> is <see langword="null"/>. Unlike
/// ambient static state, the value belongs to the update scope and disappears with it.
/// </summary>
public interface IBotContextAccessor
{
    /// <summary>Gets the bot handling the current update, or <see langword="null"/> outside an update.</summary>
    BotInfo? BotInfo { get; }
}
