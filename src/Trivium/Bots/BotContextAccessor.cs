namespace Trivium.Bots;

/// <summary>
/// The scoped implementation of <see cref="IBotContextAccessor"/>. The dispatcher writes <see cref="BotInfo"/> once per
/// update scope; application code only reads it.
/// </summary>
public sealed class BotContextAccessor : IBotContextAccessor
{
    /// <inheritdoc />
    public BotInfo? BotInfo { get; internal set; }
}
