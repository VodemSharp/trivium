using Trivium.Sample.Postgres.Attributes;

namespace Trivium.Sample.Postgres.ValueObjects;

/// <summary>
/// The name of a conversation flow. The <c>const</c> text is what <see cref="RequireStateAttribute"/> records because
/// attribute arguments must be compile-time constants; the struct is the value passed to the repository.
/// </summary>
public readonly record struct ConversationStateName
{
    private const string CheckoutName = "checkout";
    private const string ProfileName = "profile";

    /// <summary>The compile-time onboarding flow name.</summary>
    public const string OnboardingName = "onboarding";

    /// <summary>Gets the onboarding flow.</summary>
    public static ConversationStateName Onboarding => new(OnboardingName);

    /// <summary>Gets the checkout flow.</summary>
    public static ConversationStateName Checkout => new(CheckoutName);

    /// <summary>Gets the user-global profile flow.</summary>
    public static ConversationStateName Profile => new(ProfileName);

    /// <summary>Gets the non-empty flow name.</summary>
    public string Value { get; }

    /// <summary>Initializes a conversation state name.</summary>
    /// <param name="value">The non-empty flow name.</param>
    public ConversationStateName(string value)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(value);

        Value = value;
    }
}
