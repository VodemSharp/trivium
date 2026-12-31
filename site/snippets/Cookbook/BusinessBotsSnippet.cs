using Microsoft.Extensions.DependencyInjection;
using Telegram.Bot;
using Telegram.Bot.Types;
using Trivium.Routing.Attributes;
using Trivium.Updates;

namespace Trivium.Docs.Snippets.Cookbook;

internal interface IBusinessConnectionStore
{
    void Record(string connectionId, bool enabled);
}

[BotController]
[Bot("docs-business")]
internal static class BusinessController
{
    [BusinessConnection]
    public static Task RecordConnectionAsync(TriviumContext ctx, BusinessConnection connection, CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();

        var store = ctx.Services.GetRequiredService<IBusinessConnectionStore>();
        store.Record(connection.Id, connection.IsEnabled);

        return Task.CompletedTask;
    }

    [BusinessMessage("/catalog")]
    [CommandDescription("List the business catalog.")]
    public static Task ShowCatalogAsync(TriviumContext ctx, CancellationToken ct)
    {
        return ctx.ReplyAsync("Business catalog: live photos, gifts and Stories.", ct);
    }

    [EditedBusinessMessage("/catalog")]
    [CommandDescription("Refresh the edited business catalog.")]
    public static Task RefreshCatalogAsync(TriviumContext ctx, CancellationToken ct)
    {
        return ctx.EditAsync("Business catalog refreshed.", ct);
    }

    [BusinessMessage("/read")]
    [CommandDescription("Mark the incoming business message as read.")]
    public static Task ReadAsync(TriviumContext ctx, Message message, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(message.BusinessConnectionId))
        {
            return ctx.ReplyAsync("This message has no business connection.", ct);
        }

        return ctx.BotClient.ReadBusinessMessage(
            message.BusinessConnectionId,
            message.Chat.Id,
            message.Id,
            cancellationToken: ct);
    }

    [DeletedBusinessMessages]
    public static Task HandleDeletedAsync(BusinessMessagesDeleted deleted, CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();

        _ = deleted;

        return Task.CompletedTask;
    }

    [GuestMessage("/guest")]
    public static Task AnswerGuestAsync(TriviumContext ctx, CancellationToken ct)
    {
        return ctx.AnswerGuestAsync(
            new Telegram.Bot.Types.InlineQueryResults.InlineQueryResultArticle(
                "guest-menu",
                "Guest menu",
                new Telegram.Bot.Types.InlineQueryResults.InputTextMessageContent("Guest result")),
            ct);
    }

    [ChatJoinRequest]
    public static Task AnswerJoinRequestAsync(TriviumContext ctx, ChatJoinRequest request, CancellationToken ct)
    {
        if (!string.IsNullOrWhiteSpace(request.QueryId))
        {
            return ctx.AnswerChatJoinRequestAsync(ChatJoinRequestQueryResult.Approve, ct);
        }

        ct.ThrowIfCancellationRequested();

        return Task.CompletedTask;
    }
}
