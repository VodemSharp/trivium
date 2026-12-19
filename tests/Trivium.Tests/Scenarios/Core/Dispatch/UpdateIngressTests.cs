using Telegram.Bot.Types;
using Trivium.Dispatch;
using Trivium.Exceptions;
using Trivium.Identifiers;
using Trivium.Testing.Builders;

namespace Trivium.Tests.Scenarios.Core.Dispatch;

public sealed class UpdateIngressTests
{
    [Fact]
    public async Task RunAsync_WithNoFilters_Continues()
    {
        // Arrange
        var ingress = UpdateIngress.Empty;

        // Act
        var outcome = await ingress.RunAsync(new BotId(1), UpdateBuilder.CreateMessage(), CancellationToken.None);

        // Assert
        Assert.Equal(IngressOutcome.Continue, outcome);
    }

    [Fact]
    public async Task RunAsync_WhenEveryFilterContinues_ReturnsContinue()
    {
        // Arrange
        var calls = new List<string>();
        var first = new DelegateIngressFilter((_, _, _) =>
        {
            calls.Add("first");

            return IngressOutcome.Continue;
        });

        var second = new DelegateIngressFilter((_, _, _) =>
        {
            calls.Add("second");

            return IngressOutcome.Continue;
        });

        var ingress = new UpdateIngress([first, second]);

        // Act
        var outcome = await ingress.RunAsync(new BotId(1), UpdateBuilder.CreateMessage(), CancellationToken.None);

        // Assert
        Assert.Equal(IngressOutcome.Continue, outcome);
        Assert.Equal(["first", "second"], calls);
    }

    [Fact]
    public async Task RunAsync_WhenAFilterAcknowledges_StopsAndReturnsTheOutcome()
    {
        // Arrange
        var calls = new List<string>();
        var first = new DelegateIngressFilter((_, _, _) =>
        {
            calls.Add("first");

            return IngressOutcome.Acknowledge;
        });

        var second = new DelegateIngressFilter((_, _, _) =>
        {
            calls.Add("second");

            return IngressOutcome.Continue;
        });

        var ingress = new UpdateIngress([first, second]);

        // Act
        var outcome = await ingress.RunAsync(new BotId(1), UpdateBuilder.CreateMessage(), CancellationToken.None);

        // Assert
        Assert.Equal(IngressOutcome.Acknowledge, outcome);
        Assert.Equal(["first"], calls);
    }

    [Fact]
    public async Task RunAsync_WhenAFilterDefers_StopsAndReturnsTheOutcome()
    {
        // Arrange
        var calls = new List<string>();
        var first = new DelegateIngressFilter((_, _, _) =>
        {
            calls.Add("first");

            return IngressOutcome.Defer;
        });

        var second = new DelegateIngressFilter((_, _, _) =>
        {
            calls.Add("second");

            return IngressOutcome.Continue;
        });

        var ingress = new UpdateIngress([first, second]);

        // Act
        var outcome = await ingress.RunAsync(new BotId(1), UpdateBuilder.CreateMessage(), CancellationToken.None);

        // Assert
        Assert.Equal(IngressOutcome.Defer, outcome);
        Assert.Equal(["first"], calls);
    }

    [Fact]
    public async Task RunAsync_HandsTheBotUpdateAndTokenToEachFilter()
    {
        // Arrange
        var bot = new BotId(7);
        var update = UpdateBuilder.CreateMessage();
        using var cts = new CancellationTokenSource();
        var token = cts.Token;
        BotId? capturedBot = null;
        Update? capturedUpdate = null;
        var capturedToken = CancellationToken.None;
        var filter = new DelegateIngressFilter((botId, incoming, ct) =>
        {
            capturedBot = botId;
            capturedUpdate = incoming;
            capturedToken = ct;

            return IngressOutcome.Continue;
        });

        var ingress = new UpdateIngress([filter]);

        // Act
        await ingress.RunAsync(bot, update, token);

        // Assert
        Assert.NotNull(capturedBot);
        Assert.Equal(bot, capturedBot.Value);
        Assert.Same(update, capturedUpdate);
        Assert.Equal(token, capturedToken);
    }

    [Fact]
    public async Task CompleteAsync_ForwardsToEveryFilter()
    {
        // Arrange
        var filter = new RecordingIngressFilter();
        var ingress = new UpdateIngress([filter]);

        // Act
        await ingress.CompleteAsync(new BotId(1), UpdateBuilder.CreateMessage(), CancellationToken.None);

        // Assert
        Assert.Equal(1, filter.CompleteCalls);
        Assert.Equal(0, filter.AbandonCalls);
    }

    [Fact]
    public async Task AbandonAsync_ForwardsToEveryFilter()
    {
        // Arrange
        var filter = new RecordingIngressFilter();
        var ingress = new UpdateIngress([filter]);

        // Act
        await ingress.AbandonAsync(new BotId(1), UpdateBuilder.CreateMessage(), CancellationToken.None);

        // Assert
        Assert.Equal(1, filter.AbandonCalls);
        Assert.Equal(0, filter.CompleteCalls);
    }

    [Fact]
    public async Task CompleteAsync_WhenTheUpdateIsNull_Throws()
    {
        // Act
        var exception = await Assert.ThrowsAsync<ArgumentNullException>(
            () => UpdateIngress.Empty.CompleteAsync(new BotId(1), null!, CancellationToken.None).AsTask());

        // Assert
        Assert.Equal("update", exception.ParamName);
    }

    [Fact]
    public void UpdateIngress_WhenFiltersAreNull_Throws()
    {
        // Act
        var exception = Assert.Throws<ArgumentNullException>(() => new UpdateIngress(null!));

        // Assert
        Assert.Equal("filters", exception.ParamName);
    }

    [Fact]
    public void UpdateIngress_WhenAFilterIsNull_Throws()
    {
        // Act
        var exception = Assert.Throws<TriviumConfigurationException>(() => new UpdateIngress([null!]));

        // Assert
        Assert.Contains("filter cannot be null", exception.Message);
    }

    private sealed class DelegateIngressFilter(Func<BotId, Update, CancellationToken, IngressOutcome> filter)
        : IUpdateIngressFilter
    {
        public ValueTask<IngressOutcome> FilterAsync(BotId botId, Update update, CancellationToken ct)
        {
            return ValueTask.FromResult(filter(botId, update, ct));
        }
    }

    private sealed class RecordingIngressFilter : IUpdateIngressFilter
    {
        public int CompleteCalls { get; private set; }
        public int AbandonCalls { get; private set; }

        public ValueTask<IngressOutcome> FilterAsync(BotId botId, Update update, CancellationToken ct)
        {
            return ValueTask.FromResult(IngressOutcome.Continue);
        }

        public ValueTask CompleteAsync(BotId botId, Update update, CancellationToken ct)
        {
            CompleteCalls++;

            return ValueTask.CompletedTask;
        }

        public ValueTask AbandonAsync(BotId botId, Update update, CancellationToken ct)
        {
            AbandonCalls++;

            return ValueTask.CompletedTask;
        }
    }
}
