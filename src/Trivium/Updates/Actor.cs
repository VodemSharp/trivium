namespace Trivium.Updates;

/// <summary>
/// The entity that caused an update: either a <see cref="UserActor"/> or a <see cref="ChatActor"/>, never both.
/// </summary>
/// <remarks>
/// The hierarchy is closed: the constructor is <see langword="private protected"/>, so no derived type can be
/// declared outside this assembly.
/// </remarks>
public abstract class Actor
{
    private protected Actor()
    {
    }

    // ReSharper disable once UnusedMemberInSuper.Global
    /// <summary>Gets the kind of entity that caused the update.</summary>
    public abstract ActorKind Kind { get; }
}
