using Telegram.Bot;
using Telegram.Bot.Args;
using Telegram.Bot.Exceptions;
using Telegram.Bot.Requests.Abstractions;
using Telegram.Bot.Types;
using Telegram.Bot.Types.Enums;
using Trivium.Identifiers;
using Trivium.Routing;
using Trivium.Testing.Builders;
using Trivium.Testing.Fakes;
using Trivium.Updates;

namespace Trivium.Tests.Utilities;

/// <summary>Builds update contexts and payloads shared by the context scenario tests.</summary>
internal static class ContextTestSupport
{
    internal static TriviumContext CreateContext(
        Update update,
        RouteMatch? match = null,
        ITelegramBotClient? bot = null)
    {
        var services = new EmptyServiceProvider();

        return new TriviumContext(
            CreateEnvelope(update),
            bot ?? new FakeTelegramBotClient(),
            services,
            CancellationToken.None,
            match);
    }

    internal static TriviumContext CreateContext(ITelegramBotClient bot)
    {
        return CreateContext(UpdateBuilder.CreateMessage(), bot: bot);
    }

    internal static UpdateEnvelope CreateEnvelope(Update update)
    {
        return UpdateEnvelope.Create(new BotId(1), update, UpdateSource.InProcess, DateTimeOffset.UnixEpoch);
    }

    internal static Update CreateInlineCallbackUpdate()
    {
        var user = new User
        {
            Id = 9,
            FirstName = "Tester",
            IsBot = false
        };

        var callback = new CallbackQuery
        {
            Id = "callback",
            From = user,
            InlineMessageId = "inline",
            Data = "menu"
        };

        return new Update
        {
            Id = 1,
            CallbackQuery = callback
        };
    }

    internal static Message CreateMessage(long chatId, int messageId)
    {
        var chat = new Chat
        {
            Id = chatId,
            Type = ChatType.Private,
            FirstName = "Tester"
        };

        return new Message
        {
            Id = messageId,
            Chat = chat
        };
    }

    internal static ReactionTypeEmoji CreateReaction(string emoji)
    {
        return new ReactionTypeEmoji
        {
            Emoji = emoji
        };
    }

    internal static Document CreateDocument(long? sizeBytes)
    {
        return new Document
        {
            FileId = "file-id",
            FileUniqueId = "unique",
            FileSize = sizeBytes,
            FileName = "file.txt",
            MimeType = "text/plain"
        };
    }

    internal static TGFile CreateFile(long? sizeBytes)
    {
        return new TGFile
        {
            FileId = "file-id",
            FileUniqueId = "unique",
            FileSize = sizeBytes,
            FilePath = "documents/file.txt"
        };
    }

    internal sealed class EmptyServiceProvider : IServiceProvider
    {
        public object? GetService(Type serviceType)
        {
            ArgumentNullException.ThrowIfNull(serviceType);

            return null;
        }
    }

    internal sealed class ThrowingBotClient : ITelegramBotClient
    {
        private readonly Exception _failure;

        public long BotId => 1;
        public bool LocalBotServer => false;
        public TimeSpan Timeout { get; set; } = TimeSpan.FromSeconds(30);
        public IExceptionParser ExceptionsParser { get; set; } = new DefaultExceptionParser();

        event AsyncEventHandler<ApiRequestEventArgs>? ITelegramBotClient.OnMakingApiRequest
        {
            add { }
            remove { }
        }

        event AsyncEventHandler<ApiResponseEventArgs>? ITelegramBotClient.OnApiResponseReceived
        {
            add { }
            remove { }
        }

        internal ThrowingBotClient(Exception failure)
        {
            _failure = failure;
        }

        public Task<T> SendRequest<T>(IRequest<T> request, CancellationToken ct)
        {
            return Task.FromException<T>(_failure);
        }

        public Task DownloadFile(string filePath, Stream destination, CancellationToken ct)
        {
            return Task.FromException(_failure);
        }

        public Task DownloadFile(TGFile file, Stream destination, CancellationToken ct)
        {
            return Task.FromException(_failure);
        }

        public Task<bool> TestApi(CancellationToken ct)
        {
            return Task.FromException<bool>(_failure);
        }
    }
}
