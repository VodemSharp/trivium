namespace Trivium.Dispatch;

/// <summary>Whether a guard allows the matched route to run, and why it denied it.</summary>
/// <param name="IsAllowed">Whether the route may run.</param>
/// <param name="Reason">The denial reason, or <see langword="null"/> when the route is allowed.</param>
public readonly record struct GuardResult(bool IsAllowed, string? Reason)
{
    /// <summary>Gets a result that allows the route to run.</summary>
    public static GuardResult Allow { get; } = new(true, null);

    /// <summary>Creates a result that stops the route.</summary>
    /// <param name="reason">Why the route is denied.</param>
    /// <returns>The denial.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="reason"/> is <see langword="null"/>.</exception>
    public static GuardResult Deny(string reason)
    {
        ArgumentNullException.ThrowIfNull(reason);

        return new GuardResult(false, reason);
    }
}
