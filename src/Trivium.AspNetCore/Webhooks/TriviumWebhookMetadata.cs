namespace Trivium.AspNetCore.Webhooks;

/// <summary>Marks the endpoint mapped by <see cref="TriviumWebhookEndpointExtensions.MapTriviumWebhook"/>.</summary>
internal sealed class TriviumWebhookMetadata
{
    internal static readonly TriviumWebhookMetadata _instance = new();

    private TriviumWebhookMetadata()
    {
    }
}
