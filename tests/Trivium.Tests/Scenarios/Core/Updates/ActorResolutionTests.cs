using Telegram.Bot.Types;
using Telegram.Bot.Types.Enums;
using Telegram.Bot.Types.Payments;
using Trivium.Exceptions;
using Trivium.Identifiers;
using Trivium.Updates;

namespace Trivium.Tests.Scenarios.Core.Updates;

public sealed class ActorResolutionTests
{
    private const long ChatIdValue = -1001;
    private const long ChannelIdValue = -1002;
    private const long UserIdValue = 42;
    private const long GuestCallerIdValue = 44;
    private const int UpdateIdValue = 1;

    private static readonly ActorCase[] _cases = BuildCases();
    private static readonly MalformedCase[] _malformedCases = BuildMalformedCases();

    [Theory]
    [MemberData(nameof(Cases))]
    public void Create_ProducesExpectedActorAndChat(string scenario)
    {
        // Arrange
        var item = _cases.Single(item => item.Name == scenario);

        // Act
        var envelope = UpdateEnvelope.Create(new BotId(1), item.Update, UpdateSource.InProcess, default);
        var userActor = envelope.Actor as UserActor;
        var chatActor = envelope.Actor as ChatActor;

        // Assert
        Assert.Equal(item.UserId, userActor?.UserId.Value);
        Assert.Equal(item.ActorChatId, chatActor?.ChatId.Value);
        Assert.Equal(item.ChatId, envelope.Chat?.Id);
    }

    [Fact]
    public void Create_UserMessageProducesUserActor()
    {
        // Arrange
        var user = CreateUser(UserIdValue);
        var update = new Update
        {
            Id = 1,
            Message = CreateMessage(CreateGroup(), user)
        };

        // Act
        var envelope = UpdateEnvelope.Create(new BotId(1), update, UpdateSource.InProcess, default);

        // Assert
        var userActor = Assert.IsType<UserActor>(envelope.Actor);
        Actor actor = userActor;

        Assert.Equal(ActorKind.User, actor.Kind);
        Assert.Equal(UserIdValue, userActor.UserId.Value);
        Assert.Same(user, userActor.User);
    }

    [Fact]
    public void Create_ChannelPostProducesChatActor()
    {
        // Arrange
        var channel = CreateChannel();
        var update = new Update
        {
            Id = 1,
            ChannelPost = CreateMessage(channel, from: null, senderChat: channel)
        };

        // Act
        var envelope = UpdateEnvelope.Create(new BotId(1), update, UpdateSource.InProcess, default);

        // Assert
        var chatActor = Assert.IsType<ChatActor>(envelope.Actor);
        Actor actor = chatActor;

        Assert.Equal(ActorKind.Chat, actor.Kind);
        Assert.Equal(ChannelIdValue, chatActor.ChatId.Value);
        Assert.Same(channel, chatActor.Chat);
    }

    [Fact]
    public void Cases_CoverEveryUpdateKind()
    {
        // Arrange
        var all = Enum.GetValues<UpdateKind>()
            .Order()
            .ToArray();

        // Act
        var covered = _cases
            .Select(item => item.Update.Type.ToUpdateKind())
            .Distinct()
            .Order()
            .ToArray();

        // Assert
        Assert.Equal(all, covered);
    }

    [Fact]
    public void Cases_HaveUniqueNames()
    {
        // Act
        var unique = _cases
            .Select(item => item.Name)
            .Distinct()
            .Count();

        // Assert
        Assert.Equal(_cases.Length, unique);
    }

    [Theory]
    [MemberData(nameof(MalformedCases))]
    public void Create_ThrowsWhenTheActorContractIsViolated(string scenario)
    {
        // Arrange
        var item = _malformedCases.Single(item => item.Name == scenario);

        // Act
        var exception = Assert.Throws<MalformedUpdateException>(() =>
            UpdateEnvelope.Create(new BotId(1), item.Update, UpdateSource.InProcess, default));

        // Assert
        Assert.Contains(item.ExpectedMessage, exception.Message);
    }

    [Fact]
    public void Create_ReactionWithBothActorsReportsTheContractViolation()
    {
        // Arrange
        var update = new Update
        {
            Id = 7,
            MessageReaction = new MessageReactionUpdated
            {
                Chat = CreateGroup(),
                MessageId = 1,
                Date = default,
                User = CreateUser(UserIdValue),
                ActorChat = CreateChannel(),
                OldReaction = [],
                NewReaction = []
            }
        };

        // Act
        var exception = Assert.Throws<MalformedUpdateException>(() =>
            UpdateEnvelope.Create(new BotId(1), update, UpdateSource.InProcess, default));

        // Assert
        Assert.Equal("Update 7 declares 'MessageReaction' but does not carry exactly one actor.",
            exception.Message);
    }

    public static TheoryData<string> Cases()
    {
        var data = new TheoryData<string>();

        foreach (var item in _cases)
        {
            data.Add(item.Name);
        }

        return data;
    }

    public static TheoryData<string> MalformedCases()
    {
        var data = new TheoryData<string>();

        foreach (var item in _malformedCases)
        {
            data.Add(item.Name);
        }

        return data;
    }

    private static ActorCase[] BuildCases()
    {
        var user = CreateUser(UserIdValue);
        var group = CreateGroup();
        var channel = CreateChannel();
        var message = CreateMessage(group, user);
        var channelPost = CreateMessage(channel, from: null, senderChat: channel);

        var guestMessage = new Message
        {
            Id = 1,
            Chat = group,
            From = user,
            GuestBotCallerUser = CreateUser(GuestCallerIdValue)
        };

        var callback = new CallbackQuery
        {
            Id = "callback",
            From = user,
            Message = message,
            Data = "menu"
        };

        var inline = new InlineQuery
        {
            Id = "inline",
            From = user,
            Query = "query",
            Offset = string.Empty
        };

        var chosen = new ChosenInlineResult
        {
            ResultId = "result",
            From = user,
            Query = "query"
        };

        var shipping = new ShippingQuery
        {
            Id = "shipping",
            From = user,
            InvoicePayload = "payload",
            ShippingAddress = new ShippingAddress
            {
                CountryCode = "US",
                State = "CA",
                City = "San Francisco",
                StreetLine1 = "1 Main St",
                StreetLine2 = string.Empty,
                PostCode = "94105"
            }
        };

        var checkout = new PreCheckoutQuery
        {
            Id = "checkout",
            From = user,
            Currency = "USD",
            TotalAmount = 100,
            InvoicePayload = "payload",
            OrderInfo = new OrderInfo()
        };

        var poll = new Poll
        {
            Id = "poll",
            Question = "Question?",
            Options = [],
            TotalVoterCount = 0,
            IsClosed = false,
            IsAnonymous = true,
            Type = PollType.Regular,
            AllowsMultipleAnswers = false
        };

        var pollAnswer = new PollAnswer
        {
            PollId = "poll",
            User = user,
            OptionIds = [0]
        };

        var anonymousPollAnswer = new PollAnswer
        {
            PollId = "poll",
            VoterChat = channel,
            OptionIds = [0]
        };

        var member = new ChatMemberUpdated
        {
            Chat = group,
            From = user,
            Date = default,
            OldChatMember = new ChatMemberMember
            {
                User = user
            },
            NewChatMember = new ChatMemberMember
            {
                User = user
            }
        };

        var joinRequest = new ChatJoinRequest
        {
            Chat = group,
            From = user,
            Date = default,
            UserChatId = 1
        };

        var connection = new BusinessConnection
        {
            Id = "business",
            User = user,
            UserChatId = 1,
            Date = default,
            IsEnabled = true
        };

        var deleted = new BusinessMessagesDeleted
        {
            Chat = group,
            BusinessConnectionId = "business",
            MessageIds = [1]
        };

        var reaction = new MessageReactionUpdated
        {
            Chat = group,
            MessageId = 1,
            Date = default,
            User = user,
            OldReaction = [],
            NewReaction = []
        };

        var anonymousReaction = new MessageReactionUpdated
        {
            Chat = group,
            MessageId = 1,
            Date = default,
            ActorChat = channel,
            OldReaction = [],
            NewReaction = []
        };

        var reactionCount = new MessageReactionCountUpdated
        {
            Chat = group,
            MessageId = 1,
            Date = default,
            Reactions = []
        };

        var boost = new ChatBoostUpdated
        {
            Chat = group,
            Boost = new ChatBoost
            {
                BoostId = "boost",
                AddDate = default,
                ExpirationDate = default,
                Source = new ChatBoostSourcePremium
                {
                    User = user
                }
            }
        };

        var boostRemoved = new ChatBoostRemoved
        {
            Chat = group,
            BoostId = "boost",
            RemoveDate = default,
            Source = new ChatBoostSourcePremium
            {
                User = user
            }
        };

        var purchased = new PaidMediaPurchased
        {
            From = user,
            PaidMediaPayload = "payload"
        };

        var managed = new ManagedBotUpdated
        {
            Bot = CreateUser(43),
            User = user
        };

        var subscription = new BotSubscriptionUpdated
        {
            User = user,
            State = "active",
            InvoicePayload = "payload"
        };

        var stopped = new MessageGenerationStopped
        {
            Chat = group,
            DraftId = 1
        };

        var widgetQuery = new WidgetQuery
        {
            Id = "widget-query",
            From = user,
            Chat = group,
            MessageId = 11,
            ChatInstance = "chat-instance",
            Type = new WidgetQueryTypeData(),
            Data = "widget:select:option"
        };

        var sharedWidgetQuery = new SharedWidgetQuery
        {
            Id = "shared-widget-query",
            From = user,
            Type = new WidgetQueryTypeData(),
            Data = "refresh",
            WidgetId = "shared-widget"
        };

        return
        [
            CreateCase("Message", update => update.Message = message, UserIdValue, null, ChatIdValue),
            CreateCase("EditedMessage", update => update.EditedMessage = message, UserIdValue, null, ChatIdValue),
            CreateCase("ChannelPost", update => update.ChannelPost = channelPost, null, ChannelIdValue, ChannelIdValue),
            CreateCase("EditedChannelPost",
                update => update.EditedChannelPost = channelPost,
                null, ChannelIdValue, ChannelIdValue),
            CreateCase("CallbackQuery", update => update.CallbackQuery = callback, UserIdValue, null, ChatIdValue),
            CreateCase("InlineQuery", update => update.InlineQuery = inline, UserIdValue, null, null),
            CreateCase("ChosenInlineResult", update => update.ChosenInlineResult = chosen, UserIdValue, null, null),
            CreateCase("ShippingQuery", update => update.ShippingQuery = shipping, UserIdValue, null, null),
            CreateCase("PreCheckoutQuery", update => update.PreCheckoutQuery = checkout, UserIdValue, null, null),
            CreateCase("Poll", update => update.Poll = poll, null, null, null),
            CreateCase("PollAnswer", update => update.PollAnswer = pollAnswer, UserIdValue, null, null),
            CreateCase("AnonymousPollAnswer",
                update => update.PollAnswer = anonymousPollAnswer,
                null, ChannelIdValue, null),
            CreateCase("ChatMember", update => update.ChatMember = member, UserIdValue, null, ChatIdValue),
            CreateCase("MyChatMember", update => update.MyChatMember = member, UserIdValue, null, ChatIdValue),
            CreateCase("ChatJoinRequest",
                update => update.ChatJoinRequest = joinRequest,
                UserIdValue, null, ChatIdValue),
            CreateCase("BusinessConnection", update => update.BusinessConnection = connection, UserIdValue, null, null),
            CreateCase("BusinessMessage", update => update.BusinessMessage = message, UserIdValue, null, ChatIdValue),
            CreateCase("EditedBusinessMessage",
                update => update.EditedBusinessMessage = message,
                UserIdValue, null, ChatIdValue),
            CreateCase("DeletedBusinessMessages",
                update => update.DeletedBusinessMessages = deleted,
                null, null, ChatIdValue),
            CreateCase("MessageReaction", update => update.MessageReaction = reaction, UserIdValue, null, ChatIdValue),
            CreateCase("AnonymousMessageReaction",
                update => update.MessageReaction = anonymousReaction,
                null, ChannelIdValue, ChatIdValue),
            CreateCase("MessageReactionCount",
                update => update.MessageReactionCount = reactionCount,
                null, null, ChatIdValue),
            CreateCase("ChatBoost", update => update.ChatBoost = boost, UserIdValue, null, ChatIdValue),
            CreateCase("RemovedChatBoost",
                update => update.RemovedChatBoost = boostRemoved,
                UserIdValue, null, ChatIdValue),
            CreateCase("PurchasedPaidMedia", update => update.PurchasedPaidMedia = purchased, UserIdValue, null, null),
            CreateCase("GuestMessage",
                update => update.GuestMessage = guestMessage,
                GuestCallerIdValue, null, ChatIdValue),
            CreateCase("ManagedBot", update => update.ManagedBot = managed, UserIdValue, null, null),
            CreateCase("Subscription", update => update.Subscription = subscription, UserIdValue, null, null),
            CreateCase("StoppedMessageGeneration",
                update => update.StoppedMessageGeneration = stopped,
                null, null, ChatIdValue),
            CreateCase("WidgetQuery",
                update => update.WidgetQuery = widgetQuery,
                UserIdValue, null, ChatIdValue),
            CreateCase("SharedWidgetQuery",
                update => update.SharedWidgetQuery = sharedWidgetQuery,
                UserIdValue, null, null),
            CreateCase("Unknown", _ => { }, null, null, null)
        ];
    }

    private static MalformedCase[] BuildMalformedCases()
    {
        var user = CreateUser(UserIdValue);
        var group = CreateGroup();
        var channel = CreateChannel();

        return
        [
            new MalformedCase("PollAnswerWithoutActor",
                new Update
                {
                    Id = UpdateIdValue,
                    PollAnswer = new PollAnswer
                    {
                        PollId = "poll",
                        OptionIds = [0]
                    }
                },
                "declares 'PollAnswer' but does not carry exactly one actor."),
            new MalformedCase("PollAnswerWithBothActors",
                new Update
                {
                    Id = UpdateIdValue,
                    PollAnswer = new PollAnswer
                    {
                        PollId = "poll",
                        User = user,
                        VoterChat = channel,
                        OptionIds = [0]
                    }
                },
                "declares 'PollAnswer' but does not carry exactly one actor."),
            new MalformedCase("MessageReactionWithoutActor",
                new Update
                {
                    Id = UpdateIdValue,
                    MessageReaction = new MessageReactionUpdated
                    {
                        Chat = group,
                        MessageId = 1,
                        Date = default,
                        OldReaction = [],
                        NewReaction = []
                    }
                },
                "declares 'MessageReaction' but does not carry exactly one actor."),
            new MalformedCase("MessageReactionWithBothActors",
                new Update
                {
                    Id = UpdateIdValue,
                    MessageReaction = new MessageReactionUpdated
                    {
                        Chat = group,
                        MessageId = 1,
                        Date = default,
                        User = user,
                        ActorChat = channel,
                        OldReaction = [],
                        NewReaction = []
                    }
                },
                "declares 'MessageReaction' but does not carry exactly one actor."),
            new MalformedCase("MessageWithoutActor",
                new Update
                {
                    Id = UpdateIdValue,
                    Message = CreateMessage(group, from: null)
                },
                "The update carries no user actor.")
        ];
    }

    private static ActorCase CreateCase(
        string name,
        Action<Update> configure,
        long? userId,
        long? actorChatId,
        long? chatId)
    {
        var update = new Update
        {
            Id = UpdateIdValue
        };

        configure(update);

        return new ActorCase(name, update, userId, actorChatId, chatId);
    }

    private static User CreateUser(long id)
    {
        return new User
        {
            Id = id,
            FirstName = "Tester",
            IsBot = false
        };
    }

    private static Chat CreateGroup()
    {
        return new Chat
        {
            Id = ChatIdValue,
            Type = ChatType.Supergroup,
            Title = "Test group"
        };
    }

    private static Chat CreateChannel()
    {
        return new Chat
        {
            Id = ChannelIdValue,
            Type = ChatType.Channel,
            Title = "Test channel"
        };
    }

    private static Message CreateMessage(Chat chat, User? from, Chat? senderChat = null)
    {
        return new Message
        {
            Id = 1,
            Chat = chat,
            From = from,
            SenderChat = senderChat
        };
    }

    private sealed record ActorCase(string Name, Update Update, long? UserId, long? ActorChatId, long? ChatId);

    private sealed record MalformedCase(string Name, Update Update, string ExpectedMessage);
}
