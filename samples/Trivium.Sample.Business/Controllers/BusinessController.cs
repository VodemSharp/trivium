using System.Globalization;
using Telegram.Bot;
using Telegram.Bot.Types;
using Telegram.Bot.Types.InlineQueryResults;
using Telegram.Bot.Types.Payments;
using Trivium.Routing.Attributes;
using Trivium.Sample.Business.Services;
using Trivium.Updates;

namespace Trivium.Sample.Business.Controllers;

[BotController]
internal sealed partial class BusinessController(
    BusinessConnectionState businessState,
    ILogger<BusinessController> logger)
{
    [MessageCommand("/start")]
    [CommandDescription("Show how the business sample routes updates.")]
    public Task StartAsync(TriviumContext ctx, CancellationToken ct)
    {
        LogHandlerInvoked(logger, nameof(StartAsync));

        return ctx.ReplyAsync(
            "Trivium business sample is running. Use /refund or send a business message.",
            ct);
    }

    [MessageCommand("/refund")]
    [CommandDescription("Refund a Stars payment made by the current user.")]
    public Task RefundAsync(TriviumContext ctx, CancellationToken ct)
    {
        LogHandlerInvoked(logger, nameof(RefundAsync));

        return ctx.RefundStarPaymentAsync("sample-charge-id", ct);
    }

    [MessageCommand("/gift")]
    [CommandDescription("Send a sample gift to the current chat.")]
    public Task GiftAsync(TriviumContext ctx, Message message, CancellationToken ct)
    {
        LogHandlerInvoked(logger, nameof(GiftAsync));

        return ctx.BotClient.SendGift(
            message.Chat.Id,
            giftId: "sample-gift",
            text: "A gift from Trivium",
            cancellationToken: ct);
    }

    [BusinessConnection]
    public Task ConnectionAsync(
        BusinessConnection connection,
        CancellationToken ct)
    {
        LogHandlerInvoked(logger, nameof(ConnectionAsync));

        ct.ThrowIfCancellationRequested();

        businessState.RecordConnection(connection.IsEnabled);

        return Task.CompletedTask;
    }

    [BusinessMessage("/catalog")]
    [CommandDescription("List the business catalog.")]
    public Task CatalogAsync(TriviumContext ctx, CancellationToken ct)
    {
        LogHandlerInvoked(logger, nameof(CatalogAsync));

        return ctx.ReplyAsync("Business catalog: live photos, gifts and Stories.", ct);
    }

    [BusinessMessage("/read")]
    [CommandDescription("Mark the incoming business message as read.")]
    public Task ReadAsync(TriviumContext ctx, Message message, CancellationToken ct)
    {
        LogHandlerInvoked(logger, nameof(ReadAsync));

        var connectionId = RequireBusinessConnection(message);

        return ctx.BotClient.ReadBusinessMessage(connectionId, message.Chat.Id, message.Id, cancellationToken: ct);
    }

    [BusinessMessage("/delete")]
    [CommandDescription("Delete the incoming business message.")]
    public Task DeleteAsync(TriviumContext ctx, Message message, CancellationToken ct)
    {
        LogHandlerInvoked(logger, nameof(DeleteAsync));

        var connectionId = RequireBusinessConnection(message);

        return ctx.BotClient.DeleteBusinessMessages(connectionId, [message.Id], cancellationToken: ct);
    }

    [EditedBusinessMessage("/catalog")]
    [CommandDescription("Refresh the edited business catalog.")]
    public Task EditedCatalogAsync(TriviumContext ctx, CancellationToken ct)
    {
        LogHandlerInvoked(logger, nameof(EditedCatalogAsync));

        return ctx.EditAsync("Business catalog refreshed.", ct);
    }

    [DeletedBusinessMessages]
    public Task DeletedAsync(
        BusinessMessagesDeleted deleted,
        CancellationToken ct)
    {
        LogHandlerInvoked(logger, nameof(DeletedAsync));

        ct.ThrowIfCancellationRequested();

        businessState.RecordDeletedMessages(deleted.MessageIds);

        return Task.CompletedTask;
    }

    [BusinessMessage("/profile")]
    [CommandDescription("Rename the connected business account.")]
    public Task ProfileAsync(TriviumContext ctx, Message message, CancellationToken ct)
    {
        LogHandlerInvoked(logger, nameof(ProfileAsync));

        var connectionId = RequireBusinessConnection(message);

        return ctx.BotClient.SetBusinessAccountName(connectionId, "Trivium Business", cancellationToken: ct);
    }

    [BusinessMessage("/story")]
    [CommandDescription("Post a Story for the connected business account.")]
    public Task StoryAsync(TriviumContext ctx, Message message, CancellationToken ct)
    {
        LogHandlerInvoked(logger, nameof(StoryAsync));

        var connectionId = RequireBusinessConnection(message);

        var content = new InputStoryContentPhoto
        {
            Photo = new InputFileId("sample-story-photo")
        };

        return ctx.BotClient.PostStory(
            connectionId,
            content,
            activePeriod: 86400,
            caption: "Trivium business Story",
            cancellationToken: ct);
    }

    [BusinessMessage("/checklist")]
    [CommandDescription("Send a business checklist.")]
    public Task ChecklistAsync(TriviumContext ctx, Message message, CancellationToken ct)
    {
        LogHandlerInvoked(logger, nameof(ChecklistAsync));

        var connectionId = RequireBusinessConnection(message);

        var checklist = new InputChecklist
        {
            Title = "Business checklist",
            Tasks =
            [
                new InputChecklistTask
                {
                    Id = 1,
                    Text = "Reply to the customer"
                },
                new InputChecklistTask
                {
                    Id = 2,
                    Text = "Send the invoice"
                }
            ]
        };

        return ctx.BotClient.SendChecklist(connectionId, message.Chat.Id, checklist, cancellationToken: ct);
    }

    [BusinessMessage("/balance")]
    [CommandDescription("Read the connected business account Stars balance.")]
    public async Task BalanceAsync(TriviumContext ctx, Message message, CancellationToken ct)
    {
        LogHandlerInvoked(logger, nameof(BalanceAsync));

        var connectionId = RequireBusinessConnection(message);
        var balance = await ctx.BotClient.GetBusinessAccountStarBalance(connectionId, ct);

        await ctx.ReplyAsync(
            string.Create(CultureInfo.InvariantCulture, $"Business Stars balance: {balance.Amount}."),
            ct);
    }

    [BusinessMessage("/gifts")]
    [CommandDescription("Count the gifts owned by the connected business account.")]
    public async Task GiftsAsync(TriviumContext ctx, Message message, CancellationToken ct)
    {
        LogHandlerInvoked(logger, nameof(GiftsAsync));

        var connectionId = RequireBusinessConnection(message);
        var gifts = await ctx.BotClient.GetBusinessAccountGifts(connectionId, cancellationToken: ct);

        await ctx.ReplyAsync(
            string.Create(CultureInfo.InvariantCulture, $"Business account owns {gifts.TotalCount} gifts."),
            ct);
    }

    [PreCheckoutQuery]
    public Task PreCheckoutAsync(TriviumContext ctx, CancellationToken ct)
    {
        LogHandlerInvoked(logger, nameof(PreCheckoutAsync));

        return ctx.AnswerPreCheckoutAsync(ct);
    }

    [PurchasedPaidMedia]
    public Task PurchasedPaidMediaAsync(
        PaidMediaPurchased purchased,
        CancellationToken ct)
    {
        LogHandlerInvoked(logger, nameof(PurchasedPaidMediaAsync));

        ct.ThrowIfCancellationRequested();

        businessState.RecordPaidMediaPayload(purchased.PaidMediaPayload);

        return Task.CompletedTask;
    }

    [GuestMessage("/guest")]
    public Task GuestAsync(TriviumContext ctx, CancellationToken ct)
    {
        LogHandlerInvoked(logger, nameof(GuestAsync));

        InlineQueryResult result = new InlineQueryResultArticle(
            "business-guest",
            "Business guest menu",
            new InputTextMessageContent("Trivium business sample guest result."));

        return ctx.AnswerGuestAsync(result, ct);
    }

    [ChatJoinRequest]
    public Task JoinRequestAsync(
        TriviumContext ctx,
        ChatJoinRequest request,
        CancellationToken ct)
    {
        LogHandlerInvoked(logger, nameof(JoinRequestAsync));

        if (!string.IsNullOrWhiteSpace(request.QueryId))
        {
            return ctx.AnswerChatJoinRequestAsync(ChatJoinRequestQueryResult.Approve, ct);
        }

        ct.ThrowIfCancellationRequested();

        return Task.CompletedTask;
    }

    [MessageReaction]
    public Task ReactionAsync(
        MessageReactionUpdated reaction,
        CancellationToken ct)
    {
        LogHandlerInvoked(logger, nameof(ReactionAsync));

        ct.ThrowIfCancellationRequested();

        businessState.RecordReactions(reaction.NewReaction.Length);

        return Task.CompletedTask;
    }

    private static string RequireBusinessConnection(Message message)
    {
        return !string.IsNullOrWhiteSpace(message.BusinessConnectionId)
            ? message.BusinessConnectionId
            : throw new InvalidOperationException("This business message carries no business connection.");
    }

    [LoggerMessage(
        EventId = 1,
        EventName = "BusinessHandlerInvoked",
        Level = LogLevel.Debug,
        Message = "Business handler {Handler} invoked.")]
    private static partial void LogHandlerInvoked(ILogger logger, string handler);
}
