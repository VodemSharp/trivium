using Telegram.Bot.Requests;
using Telegram.Bot.Types;
using Telegram.Bot.Types.Enums;
using Trivium.Dispatch;
using Trivium.Routing;
using Trivium.Testing.Builders;
using Trivium.Testing.Harness;
using Trivium.Updates;

namespace Trivium.Tests.Scenarios.Hosting.Resilience;

public sealed class GracefulDegradationTests
{
    [Fact]
    public async Task DispatchAsync_WhenDataAccessFailsAndTheHandlerDegrades_RunsToCompletion()
    {
        // Arrange
        var route = new MessageRoute(UpdateKind.Message, "/degraded");
        var table = TriviumRouteTable.Create([route]);
        var host = new TriviumTestHostBuilder(table)
            .AddHandler(route, HandleDegradedAsync)
            .Build();

        host.Client.Enqueue(CreateMessage());

        // Act
        var ct = TestContext.Current.CancellationToken;
        var result = await host.DispatchAsync(UpdateBuilder.CreateMessage("/degraded"), ct);

        // Assert
        await host.DisposeAsync();
        Assert.Equal(DispatchResult.Dispatched, result);

        var request = Assert.IsType<SendMessageRequest>(Assert.Single(host.Client.Requests));

        Assert.Equal("Features are temporarily limited.", request.Text);
    }

    [Fact]
    public async Task DispatchAsync_WhenDataAccessFailsAndTheHandlerRethrows_ReportsFailure()
    {
        // Arrange
        var route = new MessageRoute(UpdateKind.Message, "/fail");
        var table = TriviumRouteTable.Create([route]);
        var errorHandler = new RecordingErrorHandler();
        var host = new TriviumTestHostBuilder(table)
            .AddHandler(route, HandleFailingAsync)
            .UseErrorHandler(errorHandler)
            .Build();

        // Act
        var ct = TestContext.Current.CancellationToken;
        var result = await host.DispatchAsync(UpdateBuilder.CreateMessage("/fail"), ct);

        // Assert
        await host.DisposeAsync();
        Assert.Equal(DispatchResult.Failed, result);
        Assert.Equal(1, errorHandler.Calls);
    }

    private static async ValueTask HandleDegradedAsync(TriviumContext ctx, CancellationToken ct)
    {
        try
        {
            await ReadStateAsync(ct);
        }
        catch (InvalidOperationException)
        {
            await ctx.ReplyAsync("Features are temporarily limited.", ct);
        }
    }

    private static async ValueTask HandleFailingAsync(TriviumContext ctx, CancellationToken ct)
    {
        await ReadStateAsync(ct);
    }

    private static ValueTask<int> ReadStateAsync(CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();

        return ValueTask.FromException<int>(new InvalidOperationException("database unavailable"));
    }

    private static Message CreateMessage()
    {
        return new Message
        {
            Id = 1,
            Date = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc),
            Chat = new Chat
            {
                Id = 1,
                Type = ChatType.Private,
                FirstName = "Tester"
            }
        };
    }

    private sealed class RecordingErrorHandler : IUpdateErrorHandler
    {
        internal int Calls { get; private set; }

        public ValueTask HandleAsync(TriviumContext ctx, Exception exception, CancellationToken ct)
        {
            Calls++;

            return ValueTask.CompletedTask;
        }
    }
}
