using System.Text;
using System.Text.Json;
using Telegram.Bot;
using Trivium.Testing.Builders;

namespace Trivium.IntegrationTests.Utilities;

internal static class WebhookTestSupport
{
    internal const string SecretHeader = "X-Telegram-Bot-Api-Secret-Token";
    internal const string Secret = "local-webhook-secret";

    internal static string PathFor(long botId)
    {
        return $"/trivium/bots/{botId}/updates";
    }

    internal static async Task<HttpResponseMessage> PostAsync(
        HttpClient client,
        string path,
        string text,
        CancellationToken ct,
        string? secret = Secret,
        Action<HttpRequestMessage>? configureRequest = null)
    {
        var update = UpdateBuilder.CreateMessage(text);
        var json = JsonSerializer.Serialize(update, JsonBotSerializerContext.Default.Update);

        using var request = new HttpRequestMessage(HttpMethod.Post, path);
        request.Content = new StringContent(json, Encoding.UTF8, "application/json");

        if (secret is not null)
        {
            request.Headers.Add(SecretHeader, secret);
        }

        configureRequest?.Invoke(request);

        return await client.SendAsync(request, ct);
    }
}
