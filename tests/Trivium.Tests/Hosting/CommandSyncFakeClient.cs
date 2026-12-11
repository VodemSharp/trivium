using Telegram.Bot;
using Telegram.Bot.Args;
using Telegram.Bot.Exceptions;
using Telegram.Bot.Requests;
using Telegram.Bot.Requests.Abstractions;
using Telegram.Bot.Types;
using Telegram.Bot.Types.Enums;
using Trivium.Testing;

namespace Trivium.Tests.Hosting;

/// <summary>
/// A command client that keeps the commands of every scope in memory, records the command requests, and can fail a
/// chosen scope so tests exercise the best-effort path.
/// </summary>
internal sealed class CommandSyncFakeClient : ITelegramBotClient
{
    private readonly FakeTelegramBotClient _inner;
    private readonly Dictionary<string, BotCommand[]> _commands = new(StringComparer.Ordinal);
    private readonly HashSet<string> _failingScopes = new(StringComparer.Ordinal);

    internal CommandSyncFakeClient(long botId)
    {
        _inner = new FakeTelegramBotClient(botId);
    }

    internal List<GetMyCommandsRequest> GetRequests { get; } = [];

    internal List<SetMyCommandsRequest> SetRequests { get; } = [];

    internal List<DeleteMyCommandsRequest> DeleteRequests { get; } = [];

    public long BotId => _inner.BotId;

    public bool LocalBotServer => _inner.LocalBotServer;

    public TimeSpan Timeout
    {
        get => _inner.Timeout;
        set => _inner.Timeout = value;
    }

    public IExceptionParser ExceptionsParser
    {
        get => _inner.ExceptionsParser;
        set => _inner.ExceptionsParser = value;
    }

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

    internal void Seed(BotCommandScope? scope, params BotCommand[] commands)
    {
        _commands[Key(scope)] = commands;
    }

    internal void Fail(BotCommandScope? scope)
    {
        _failingScopes.Add(Key(scope));
    }

    internal IReadOnlyList<BotCommand> Commands(BotCommandScope? scope)
    {
        return _commands.TryGetValue(Key(scope), out var commands) ? commands : [];
    }

    public async Task<T> SendRequest<T>(IRequest<T> request, CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();

        switch (request)
        {
            case GetMyCommandsRequest get:
            {
                GetRequests.Add(get);
                EnsureScopeSucceeds(get.Scope);

                return (T)(object)Commands(get.Scope).ToArray();
            }
            case SetMyCommandsRequest set:
            {
                SetRequests.Add(set);
                EnsureScopeSucceeds(set.Scope);
                _commands[Key(set.Scope)] = [.. set.Commands];

                return (T)(object)true;
            }
            case DeleteMyCommandsRequest delete:
            {
                DeleteRequests.Add(delete);
                EnsureScopeSucceeds(delete.Scope);
                _commands.Remove(Key(delete.Scope));

                return (T)(object)true;
            }
            default:
            {
                return await _inner.SendRequest(request, ct);
            }
        }
    }

    public Task DownloadFile(string filePath, Stream destination, CancellationToken ct)
    {
        return _inner.DownloadFile(filePath, destination, ct);
    }

    public Task DownloadFile(TGFile file, Stream destination, CancellationToken ct)
    {
        return _inner.DownloadFile(file, destination, ct);
    }

    public Task<bool> TestApi(CancellationToken ct)
    {
        return _inner.TestApi(ct);
    }

    private static string Key(BotCommandScope? scope)
    {
        if (scope is null)
        {
            return nameof(BotCommandScopeType.Default);
        }

        return scope switch
        {
            BotCommandScopeChat chat => $"chat:{chat.ChatId}",
            BotCommandScopeChatAdministrators administrators => $"chat-administrators:{administrators.ChatId}",
            BotCommandScopeChatMember member => $"chat-member:{member.ChatId}:{member.UserId}",
            _ => scope.Type.ToString()
        };
    }

    private void EnsureScopeSucceeds(BotCommandScope? scope)
    {
        if (_failingScopes.Contains(Key(scope)))
        {
            throw new InvalidOperationException("The command API failed for this scope.");
        }
    }
}
