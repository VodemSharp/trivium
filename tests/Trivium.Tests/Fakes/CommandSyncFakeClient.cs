using Telegram.Bot.Requests;
using Telegram.Bot.Requests.Abstractions;
using Telegram.Bot.Types;
using Telegram.Bot.Types.Enums;

namespace Trivium.Tests.Fakes;

/// <summary>
/// A command client that keeps the commands of every scope and language in memory, records the command requests, and
/// can fail a chosen scope so tests exercise the best-effort path.
/// </summary>
internal sealed class CommandSyncFakeClient : DelegatingFakeTelegramBotClient
{
    private readonly Dictionary<string, BotCommand[]> _commands = new(StringComparer.Ordinal);
    private readonly HashSet<string> _failingScopes = new(StringComparer.Ordinal);

    internal List<GetMyCommandsRequest> GetRequests { get; } = [];
    internal List<SetMyCommandsRequest> SetRequests { get; } = [];
    internal List<DeleteMyCommandsRequest> DeleteRequests { get; } = [];

    internal CommandSyncFakeClient(long botId)
        : base(botId)
    {
    }

    internal void Seed(BotCommandScope? scope, params BotCommand[] commands)
    {
        Seed(scope, languageCode: null, commands);
    }

    internal void Fail(BotCommandScope? scope, string? languageCode = null)
    {
        _failingScopes.Add(Key(scope, languageCode));
    }

    public override async Task<T> SendRequest<T>(IRequest<T> request, CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();

        switch (request)
        {
            case GetMyCommandsRequest get:
            {
                GetRequests.Add(get);
                EnsureScopeSucceeds(get.Scope, get.LanguageCode);

                return (T)(object)Commands(get.Scope, get.LanguageCode);
            }
            case SetMyCommandsRequest set:
            {
                SetRequests.Add(set);
                EnsureScopeSucceeds(set.Scope, set.LanguageCode);
                _commands[Key(set.Scope, set.LanguageCode)] = [.. set.Commands];

                return (T)(object)true;
            }
            case DeleteMyCommandsRequest delete:
            {
                DeleteRequests.Add(delete);
                EnsureScopeSucceeds(delete.Scope, delete.LanguageCode);
                _commands.Remove(Key(delete.Scope, delete.LanguageCode));

                return (T)(object)true;
            }
            default:
            {
                return await base.SendRequest(request, ct);
            }
        }
    }

    private void Seed(BotCommandScope? scope, string? languageCode, params BotCommand[] commands)
    {
        _commands[Key(scope, languageCode)] = commands;
    }

    private BotCommand[] Commands(BotCommandScope? scope, string? languageCode)
    {
        return _commands.TryGetValue(Key(scope, languageCode), out var commands) ? commands : [];
    }

    private static string Key(BotCommandScope? scope, string? languageCode)
    {
        var language = string.IsNullOrEmpty(languageCode) ? string.Empty : languageCode;

        if (scope is null)
        {
            return $"{nameof(BotCommandScopeType.Default)}:{language}";
        }

        return scope switch
        {
            BotCommandScopeChat chat => $"chat:{chat.ChatId}:{language}",
            BotCommandScopeChatAdministrators administrators =>
                $"chat-administrators:{administrators.ChatId}:{language}",
            BotCommandScopeChatMember member => $"chat-member:{member.ChatId}:{member.UserId}:{language}",
            _ => $"{scope.Type}:{language}"
        };
    }

    private void EnsureScopeSucceeds(BotCommandScope? scope, string? languageCode)
    {
        if (_failingScopes.Contains(Key(scope, languageCode)))
        {
            throw new InvalidOperationException("The command API failed for this scope.");
        }
    }
}
