using Telegram.Bot.Requests;
using Telegram.Bot.Types;
using Telegram.Bot.Types.Enums;
using Trivium.Dispatch;
using Trivium.Routing;
using Trivium.Testing.Builders;
using Trivium.Testing.Harness;
using Trivium.Updates;
using Xunit;

namespace Trivium.Docs.Snippets.Cookbook;

public sealed class StartCommandTests
{
    [Fact]
    public async Task StartRepliesThroughTheFakeClientAsync()
    {
        var route = new MessageRoute(UpdateKind.Message, "/start");
        var table = TriviumRouteTable.Create([route]);
        await using var host = new TriviumTestHostBuilder(table)
            .AddHandler(route, (ctx, ct) => new ValueTask(ctx.SendAsync("hello", ct)))
            .Build();

        host.Client.Enqueue(new Message
        {
            Id = 1,
            Date = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc),
            Chat = new Chat
            {
                Id = 42,
                Type = ChatType.Private,
                FirstName = "Tester"
            }
        });

        var ct = TestContext.Current.CancellationToken;
        var update = UpdateBuilder.CreateMessage(chatId: 42, userId: 7);
        var result = await host.DispatchAsync(update, ct);
        var request = Assert.Single(host.Client.Requests.OfType<SendMessageRequest>());

        Assert.Equal(DispatchResult.Dispatched, result);
        Assert.Equal("hello", request.Text);
        var chatId = request.ChatId;

        Assert.NotNull(chatId);
        Assert.Equal(42, chatId.Identifier);
    }
}
