using System.Reflection;
using Microsoft.Extensions.DependencyInjection;
using Telegram.Bot;
using Telegram.Bot.Types;
using Telegram.Bot.Types.Enums;
using Trivium.Dispatch;
using Trivium.Identifiers;
using Trivium.Routing;
using Trivium.Testing.Builders;
using Trivium.Testing.Fakes;
using Trivium.Updates;

namespace Trivium.Generators.Tests.Scenarios.Emission;

public sealed class UpdateKindCoverageTests
{
    private const string Source = """
        using System.Collections.Generic;
        using Telegram.Bot.Types;
        using Telegram.Bot.Types.Payments;

        [BotController]
        internal static class SampleController
        {
            internal static readonly List<string> Calls = [];

            internal static object? LastPayload;

            [BusinessConnection]
            public static Task OnBusinessConnection(TriviumContext ctx, BusinessConnection payload)
            {
                Capture(ctx, payload);

                return Task.CompletedTask;
            }

            [BusinessMessage("/business")]
            [CommandDescription("Business message")]
            public static Task OnBusinessMessage(TriviumContext ctx, Message payload)
            {
                Capture(ctx, payload);

                return Task.CompletedTask;
            }

            [CallbackQuery]
            public static Task OnCallbackQuery(TriviumContext ctx, CallbackQuery payload)
            {
                Capture(ctx, payload);

                return Task.CompletedTask;
            }

            [ChannelPostCommand]
            public static Task OnChannelPost(TriviumContext ctx, Message payload)
            {
                Capture(ctx, payload);

                return Task.CompletedTask;
            }

            [ChatBoost]
            public static Task OnChatBoost(TriviumContext ctx, ChatBoostUpdated payload)
            {
                Capture(ctx, payload);

                return Task.CompletedTask;
            }

            [ChatJoinRequest]
            public static Task OnChatJoinRequest(TriviumContext ctx, ChatJoinRequest payload)
            {
                Capture(ctx, payload);

                return Task.CompletedTask;
            }

            [ChatMember]
            public static Task OnChatMember(TriviumContext ctx, ChatMemberUpdated payload)
            {
                Capture(ctx, payload);

                return Task.CompletedTask;
            }

            [ChosenInlineResult]
            public static Task OnChosenInlineResult(TriviumContext ctx, ChosenInlineResult payload)
            {
                Capture(ctx, payload);

                return Task.CompletedTask;
            }

            [DeletedBusinessMessages]
            public static Task OnDeletedBusinessMessages(TriviumContext ctx, BusinessMessagesDeleted payload)
            {
                Capture(ctx, payload);

                return Task.CompletedTask;
            }

            [EditedBusinessMessage("/business-edit")]
            [CommandDescription("Edited business message")]
            public static Task OnEditedBusinessMessage(TriviumContext ctx, Message payload)
            {
                Capture(ctx, payload);

                return Task.CompletedTask;
            }

            [EditedChannelPostCommand]
            public static Task OnEditedChannelPost(TriviumContext ctx, Message payload)
            {
                Capture(ctx, payload);

                return Task.CompletedTask;
            }

            [EditedMessageCommand("/edited")]
            [CommandDescription("Edited message")]
            public static Task OnEditedMessage(TriviumContext ctx, Message payload)
            {
                Capture(ctx, payload);

                return Task.CompletedTask;
            }

            [GuestMessage]
            public static Task OnGuestMessage(TriviumContext ctx, Message payload)
            {
                Capture(ctx, payload);

                return Task.CompletedTask;
            }

            [InlineQuery]
            public static Task OnInlineQuery(TriviumContext ctx, InlineQuery payload)
            {
                Capture(ctx, payload);

                return Task.CompletedTask;
            }

            [ManagedBot]
            public static Task OnManagedBot(TriviumContext ctx, ManagedBotUpdated payload)
            {
                Capture(ctx, payload);

                return Task.CompletedTask;
            }

            [MessageCommand("/message")]
            [CommandDescription("Message")]
            public static Task OnMessage(TriviumContext ctx, Message payload)
            {
                Capture(ctx, payload);

                return Task.CompletedTask;
            }

            [MessageReaction]
            public static Task OnMessageReaction(TriviumContext ctx, MessageReactionUpdated payload)
            {
                Capture(ctx, payload);

                return Task.CompletedTask;
            }

            [MessageReactionCount]
            public static Task OnMessageReactionCount(TriviumContext ctx, MessageReactionCountUpdated payload)
            {
                Capture(ctx, payload);

                return Task.CompletedTask;
            }

            [MyChatMember]
            public static Task OnMyChatMember(TriviumContext ctx, ChatMemberUpdated payload)
            {
                Capture(ctx, payload);

                return Task.CompletedTask;
            }

            [Poll]
            public static Task OnPoll(TriviumContext ctx, Poll payload)
            {
                Capture(ctx, payload);

                return Task.CompletedTask;
            }

            [PollAnswer]
            public static Task OnPollAnswer(TriviumContext ctx, PollAnswer payload)
            {
                Capture(ctx, payload);

                return Task.CompletedTask;
            }

            [PreCheckoutQuery]
            public static Task OnPreCheckoutQuery(TriviumContext ctx, PreCheckoutQuery payload)
            {
                Capture(ctx, payload);

                return Task.CompletedTask;
            }

            [PurchasedPaidMedia]
            public static Task OnPurchasedPaidMedia(TriviumContext ctx, PaidMediaPurchased payload)
            {
                Capture(ctx, payload);

                return Task.CompletedTask;
            }

            [RemovedChatBoost]
            public static Task OnRemovedChatBoost(TriviumContext ctx, ChatBoostRemoved payload)
            {
                Capture(ctx, payload);

                return Task.CompletedTask;
            }

            [ShippingQuery]
            public static Task OnShippingQuery(TriviumContext ctx, ShippingQuery payload)
            {
                Capture(ctx, payload);

                return Task.CompletedTask;
            }

            [StoppedMessageGeneration]
            public static Task OnStoppedMessageGeneration(TriviumContext ctx, MessageGenerationStopped payload)
            {
                Capture(ctx, payload);

                return Task.CompletedTask;
            }

            [Subscription]
            public static Task OnSubscription(TriviumContext ctx, BotSubscriptionUpdated payload)
            {
                Capture(ctx, payload);

                return Task.CompletedTask;
            }

            [WidgetQuery]
            public static Task OnWidgetQuery(TriviumContext ctx, WidgetQuery payload)
            {
                Capture(ctx, payload);

                return Task.CompletedTask;
            }

            [SharedWidgetQuery]
            public static Task OnSharedWidgetQuery(TriviumContext ctx, SharedWidgetQuery payload)
            {
                Capture(ctx, payload);

                return Task.CompletedTask;
            }

            [UpdateHandler]
            public static Task OnUnknown(TriviumContext ctx)
            {
                Capture(ctx, null);

                return Task.CompletedTask;
            }

            internal static void Capture(TriviumContext ctx, object? payload)
            {
                LastPayload = payload;
                Calls.Add(ctx.Envelope.Kind + ":" + (payload is null ? "none" : payload.GetType().Name));
            }
        }

        internal static class Probe
        {
            internal static string[] TakeCalls()
            {
                var calls = SampleController.Calls.ToArray();

                SampleController.Calls.Clear();

                return calls;
            }

            internal static object? TakePayload()
            {
                var payload = SampleController.LastPayload;

                SampleController.LastPayload = null;

                return payload;
            }
        }
        """;

    [Fact]
    public async Task GeneratedInvoker_DispatchesEveryUpdateKindWithItsTypedPayload()
    {
        // Arrange
        var run = GeneratorTestHost.Run(Source);

        Assert.Empty(run.CompilationErrors);
        Assert.Empty(run.Diagnostics);

        var assembly = BuildAssembly(run);
        var table = CreateTable(assembly);
        var invoker = CreateInvoker(assembly);
        var takeCalls = CreateProbe<Func<string[]>>(assembly, "Probe", "TakeCalls");
        var takePayload = CreateProbe<Func<object?>>(assembly, "Probe", "TakePayload");
        var kinds = Enum.GetValues<UpdateKind>();

        // Act
        foreach (var kind in kinds)
        {
            var update = CreateUpdate(kind);
            var envelope = UpdateEnvelope.Create(
                new BotId(1),
                update,
                UpdateSource.InProcess,
                DateTimeOffset.UnixEpoch);

            var route = FindRoute(table, kind);
            var match = new RouteMatch(
                route,
                CommandArguments.Empty,
                RouteParameters.Empty,
                kind is UpdateKind.Unknown ? RouteMatchQuality.Fallback : RouteMatchQuality.Default);

            var context = new TriviumContext(
                envelope,
                new FakeTelegramBotClient(),
                new EmptyServiceProvider(),
                CancellationToken.None,
                match);

            await invoker.InvokeAsync(route.Id, context, CancellationToken.None);

            var expectedPayload = GetPayload(update, kind);
            var payloadType = expectedPayload?.GetType();
            var payloadName = payloadType is null ? "none" : payloadType.Name;

            // Assert
            Assert.Equal([kind + ":" + payloadName], takeCalls());
            Assert.Same(expectedPayload, takePayload());
        }

        Assert.Equal(kinds.Length, table.Routes.Count);
    }

    [Fact]
    public async Task GeneratedDispatcher_RoutesUnknownUpdateToTheCatchAll()
    {
        // Arrange
        var run = GeneratorTestHost.Run(Source);

        Assert.Empty(run.CompilationErrors);
        Assert.Empty(run.Diagnostics);

        var assembly = BuildAssembly(run);
        var table = CreateTable(assembly);
        var invoker = CreateInvoker(assembly);
        var takeCalls = CreateProbe<Func<string[]>>(assembly, "Probe", "TakeCalls");
        await using var provider = new ServiceCollection().BuildServiceProvider();
        var scopeFactory = provider.GetRequiredService<IServiceScopeFactory>();
        var bots = new Dictionary<BotId, ITelegramBotClient>
        {
            [new BotId(1)] = new FakeTelegramBotClient()
        };

        var dispatcher = new TriviumDispatcher(table, bots, invoker, scopeFactory, [], []);

        // Act
        var result = await dispatcher.DispatchAsync(
            new BotId(1),
            UpdateBuilder.CreateUnknown(updateId: 7),
            CancellationToken.None);

        // Assert
        Assert.Equal(DispatchResult.Dispatched, result);
        Assert.Equal(["Unknown:none"], takeCalls());
    }

    [Fact]
    public async Task GeneratedDispatcher_DispatchesEveryUpdateKindWithoutThrowing()
    {
        // Arrange
        var run = GeneratorTestHost.Run(Source);

        Assert.Empty(run.CompilationErrors);
        Assert.Empty(run.Diagnostics);

        var assembly = BuildAssembly(run);
        var table = CreateTable(assembly);
        var invoker = CreateInvoker(assembly);
        var takeCalls = CreateProbe<Func<string[]>>(assembly, "Probe", "TakeCalls");
        await using var provider = new ServiceCollection().BuildServiceProvider();
        var scopeFactory = provider.GetRequiredService<IServiceScopeFactory>();
        var bots = new Dictionary<BotId, ITelegramBotClient>
        {
            [new BotId(1)] = new FakeTelegramBotClient()
        };

        var dispatcher = new TriviumDispatcher(table, bots, invoker, scopeFactory, [], []);
        var kinds = Enum.GetValues<UpdateKind>();
        var calls = new List<string>();

        // Act
        foreach (var kind in kinds)
        {
            var update = CreateMatchingUpdate(kind);
            var result = await dispatcher.DispatchAsync(new BotId(1), update, CancellationToken.None);

            Assert.Equal(DispatchResult.Dispatched, result);
            calls.AddRange(takeCalls());
        }

        // Assert
        Assert.Equal(kinds.Length, calls.Count);
    }

    [Fact]
    public void GeneratedAllowedUpdateSet_CoversEveryUpdateTypeWhenACatchAllExists()
    {
        // Arrange
        var run = GeneratorTestHost.Run(Source);
        var assembly = BuildAssembly(run);
        var getUpdates = CreateAllowedUpdates(assembly);

        // Act
        var updates = getUpdates("main");

        // Assert
        var expected = Enum.GetValues<UpdateType>()
            .Where(static type => type is not UpdateType.Unknown)
            .Order()
            .ToArray();

        var actual = updates
            .Order()
            .ToArray();

        Assert.Equal(expected, actual);
    }

    private static Update CreateMatchingUpdate(UpdateKind kind)
    {
        return kind switch
        {
            UpdateKind.Message => UpdateBuilder.CreateMessage("/message"),
            UpdateKind.EditedMessage => UpdateBuilder.CreateEditedMessage("/edited"),
            UpdateKind.BusinessMessage => UpdateBuilder.CreateBusinessMessage("/business"),
            UpdateKind.EditedBusinessMessage => UpdateBuilder.CreateEditedBusinessMessage("/business-edit"),
            _ => CreateUpdate(kind)
        };
    }

    private static Update CreateUpdate(UpdateKind kind)
    {
        return kind switch
        {
            UpdateKind.Message => UpdateBuilder.CreateMessage(),
            UpdateKind.EditedMessage => UpdateBuilder.CreateEditedMessage(),
            UpdateKind.ChannelPost => UpdateBuilder.CreateChannelPost(),
            UpdateKind.EditedChannelPost => UpdateBuilder.CreateEditedChannelPost(),
            UpdateKind.CallbackQuery => UpdateBuilder.CreateCallbackQuery(),
            UpdateKind.InlineQuery => UpdateBuilder.CreateInlineQuery(),
            UpdateKind.ChosenInlineResult => UpdateBuilder.CreateChosenInlineResult(),
            UpdateKind.ShippingQuery => UpdateBuilder.CreateShippingQuery(),
            UpdateKind.PreCheckoutQuery => UpdateBuilder.CreatePreCheckoutQuery(),
            UpdateKind.Poll => UpdateBuilder.CreatePoll(),
            UpdateKind.PollAnswer => UpdateBuilder.CreatePollAnswer(),
            UpdateKind.ChatMember => UpdateBuilder.CreateChatMember(),
            UpdateKind.MyChatMember => UpdateBuilder.CreateMyChatMember(),
            UpdateKind.ChatJoinRequest => UpdateBuilder.CreateChatJoinRequest(),
            UpdateKind.BusinessConnection => UpdateBuilder.CreateBusinessConnection(),
            UpdateKind.BusinessMessage => UpdateBuilder.CreateBusinessMessage(),
            UpdateKind.EditedBusinessMessage => UpdateBuilder.CreateEditedBusinessMessage(),
            UpdateKind.DeletedBusinessMessages => UpdateBuilder.CreateDeletedBusinessMessages(),
            UpdateKind.MessageReaction => UpdateBuilder.CreateMessageReaction(),
            UpdateKind.MessageReactionCount => UpdateBuilder.CreateMessageReactionCount(),
            UpdateKind.ChatBoost => UpdateBuilder.CreateChatBoost(),
            UpdateKind.RemovedChatBoost => UpdateBuilder.CreateRemovedChatBoost(),
            UpdateKind.PurchasedPaidMedia => UpdateBuilder.CreatePurchasedPaidMedia(),
            UpdateKind.GuestMessage => UpdateBuilder.CreateGuestMessage(),
            UpdateKind.ManagedBot => UpdateBuilder.CreateManagedBot(),
            UpdateKind.Subscription => UpdateBuilder.CreateSubscription(),
            UpdateKind.StoppedMessageGeneration => UpdateBuilder.CreateStoppedMessageGeneration(),
            UpdateKind.WidgetQuery => UpdateBuilder.CreateWidgetQuery(),
            UpdateKind.SharedWidgetQuery => UpdateBuilder.CreateSharedWidgetQuery(),
            UpdateKind.Unknown => UpdateBuilder.CreateUnknown(),
            _ => throw new InvalidOperationException($"No update fixture for '{kind}'.")
        };
    }

    private static Route FindRoute(TriviumRouteTable table, UpdateKind kind)
    {
        if (kind is UpdateKind.Unknown)
        {
            return Assert.Single(table.Routes.OfType<FallbackRoute>());
        }

        return Assert.Single(
            table.Routes,
            route => route switch
            {
                DefaultRoute defaultRoute => defaultRoute.Kind == kind,
                MessageRoute messageRoute => messageRoute.Kind == kind,
                _ => false
            });
    }

    private static object? GetPayload(Update update, UpdateKind kind)
    {
        if (kind is UpdateKind.Unknown)
        {
            return null;
        }

        var property = typeof(Update).GetProperty(kind.ToString(), BindingFlags.Public | BindingFlags.Instance);

        Assert.NotNull(property);

        return property.GetValue(update);
    }

    private static Assembly BuildAssembly(GeneratorRun run)
    {
        using var stream = new MemoryStream();
        var result = run.Compilation.Emit(stream);

        Assert.True(result.Success, string.Join(Environment.NewLine, result.Diagnostics));

        return Assembly.Load(stream.ToArray());
    }

    private static TriviumRouteTable CreateTable(Assembly assembly)
    {
        var provider = assembly.GetType("Trivium.Generated.TriviumRouteTableProvider", throwOnError: true);
        Assert.NotNull(provider);

        var method = provider.GetMethod("Create", BindingFlags.Static | BindingFlags.NonPublic);
        Assert.NotNull(method);

        var create = method.CreateDelegate<Func<TriviumRouteTable>>();

        return create();
    }

    private static IHandlerInvoker CreateInvoker(Assembly assembly)
    {
        var type = assembly.GetType("Trivium.Generated.TriviumHandlerInvoker", throwOnError: true);
        Assert.NotNull(type);

        var instance = Activator.CreateInstance(type);

        return Assert.IsType<IHandlerInvoker>(instance, exactMatch: false);
    }

    private static Func<string, IReadOnlyList<UpdateType>> CreateAllowedUpdates(Assembly assembly)
    {
        var set = assembly.GetType("Trivium.Generated.TriviumAllowedUpdateSet", throwOnError: true);
        Assert.NotNull(set);

        var method = set.GetMethod("Create", BindingFlags.Static | BindingFlags.NonPublic);
        Assert.NotNull(method);

        return method.CreateDelegate<Func<string, IReadOnlyList<UpdateType>>>();
    }

    private static T CreateProbe<T>(Assembly assembly, string typeName, string methodName)
        where T : Delegate
    {
        var type = assembly.GetType(typeName, throwOnError: true);
        Assert.NotNull(type);

        var method = type.GetMethod(methodName, BindingFlags.Static | BindingFlags.NonPublic);
        Assert.NotNull(method);

        return method.CreateDelegate<T>();
    }

    private sealed class EmptyServiceProvider : IServiceProvider
    {
        public object? GetService(Type serviceType)
        {
            ArgumentNullException.ThrowIfNull(serviceType);

            return null;
        }
    }
}
