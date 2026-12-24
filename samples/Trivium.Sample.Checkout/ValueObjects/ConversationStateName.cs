namespace Trivium.Sample.Checkout.ValueObjects;

/// <summary>The name of a conversation flow.</summary>
/// <param name="Value">The non-empty flow name.</param>
internal readonly record struct ConversationStateName(string Value)
{
    /// <summary>Gets the pass flow.</summary>
    internal static ConversationStateName Pass => new("pass");
}
