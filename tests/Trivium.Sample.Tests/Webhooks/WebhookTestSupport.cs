using System.Text;
using System.Text.Json;
using Telegram.Bot;
using Telegram.Bot.Types;
using Trivium.Dispatch;
using Trivium.Identifiers;
using Trivium.Testing;

namespace Trivium.Sample.Tests.Webhooks;

internal static class WebhookTestSupport
{
    internal const string SecretHeader = "X-Telegram-Bot-Api-Secret-Token";
    internal const string Secret = "local-webhook-secret";

    internal static string PathFor(long botId)
    {
        return $"/trivium/bots/{botId}/updates";
    }

    internal static Task<HttpResponseMessage> PostAsync(
        HttpClient client,
        string path,
        string text,
        CancellationToken ct,
        string? secret = Secret,
        Action<HttpRequestMessage>? configureRequest = null)
    {
        var update = UpdateBuilder.CreateMessage(text);

        return PostUpdateAsync(client, path, update, ct, secret, configureRequest);
    }

    internal static async Task<HttpResponseMessage> PostUpdateAsync(
        HttpClient client,
        string path,
        Update update,
        CancellationToken ct,
        string? secret = Secret,
        Action<HttpRequestMessage>? configureRequest = null)
    {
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

internal sealed class DelegateIngressFilter(Func<BotId, Update, CancellationToken, IngressOutcome> filter)
    : IUpdateIngressFilter
{
    public ValueTask<IngressOutcome> FilterAsync(BotId botId, Update update, CancellationToken ct)
    {
        return new ValueTask<IngressOutcome>(filter(botId, update, ct));
    }
}
