using System.Collections.ObjectModel;
using System.Globalization;
using System.Net;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Telegram.Bot;
using Telegram.Bot.Types;
using Telegram.Bot.Types.Enums;
using Trivium.Identifiers;

namespace Trivium.WebApps;

/// <summary>
/// Validates Telegram Mini App <c>initData</c> with the Bot API HMAC scheme, a constant-time signature comparison and
/// an expiry check against <see cref="TimeProvider"/>.
/// </summary>
public static class WebAppInitDataValidator
{
    private const string AuthDateField = "auth_date";
    private const string CanSendAfterField = "can_send_after";
    private const string ChatField = "chat";
    private const string ChatInstanceField = "chat_instance";
    private const string ChatTypeField = "chat_type";
    private const string HashField = "hash";
    private const string QueryIdField = "query_id";
    private const string ReceiverField = "receiver";
    private const string SignatureField = "signature";
    private const string StartParamField = "start_param";
    private const string UserField = "user";

    private static ReadOnlySpan<byte> WebAppDataKey => "WebAppData"u8;

    /// <summary>Validates the Mini App <c>initData</c> and returns its decoded fields.</summary>
    /// <param name="initData">The URL-encoded <c>initData</c> string sent by the Mini App.</param>
    /// <param name="botToken">The token of the bot that owns the Mini App.</param>
    /// <param name="maxAge">The longest accepted time since the payload was signed.</param>
    /// <param name="timeProvider">The clock used for the expiry check.</param>
    /// <returns>The validated payload fields.</returns>
    /// <exception cref="ArgumentException">
    /// Thrown when <paramref name="initData"/> or <paramref name="botToken"/> is empty or whitespace.
    /// </exception>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="timeProvider"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentOutOfRangeException">Thrown when <paramref name="maxAge"/> is not positive.</exception>
    /// <exception cref="InvalidDataException">
    /// Thrown when the payload is malformed, its signature is invalid, or it is expired or issued in the future.
    /// </exception>
    public static WebAppInitData Validate(
        string initData,
        string botToken,
        TimeSpan maxAge,
        TimeProvider timeProvider)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(initData);
        ArgumentException.ThrowIfNullOrWhiteSpace(botToken);
        ArgumentNullException.ThrowIfNull(timeProvider);

        if (maxAge <= TimeSpan.Zero)
        {
            throw new ArgumentOutOfRangeException(nameof(maxAge), maxAge, "The maximum age must be positive.");
        }

        var fields = ParseFields(initData, out var providedHash);
        var dataCheckString = BuildDataCheckString(fields);
        var secretKey = HMACSHA256.HashData(WebAppDataKey, Encoding.UTF8.GetBytes(botToken));
        var expectedHash = HMACSHA256.HashData(secretKey, Encoding.UTF8.GetBytes(dataCheckString));
        var actualHash = ParseHash(providedHash);

        if (!CryptographicOperations.FixedTimeEquals(expectedHash, actualHash))
        {
            throw new InvalidDataException("The Mini App initData signature is invalid.");
        }

        var authDate = ParseAuthDate(fields);
        var now = timeProvider.GetUtcNow();

        if (authDate > now)
        {
            throw new InvalidDataException("The Mini App initData was issued in the future.");
        }

        if (now - authDate > maxAge)
        {
            throw new InvalidDataException("The Mini App initData has expired.");
        }

        var user = fields.TryGetValue(UserField, out var userJson) ? ParseUser(userJson, UserField) : null;
        var receiver = fields.TryGetValue(ReceiverField, out var receiverJson)
            ? ParseUser(receiverJson, ReceiverField)
            : null;

        var chat = fields.TryGetValue(ChatField, out var chatJson) ? ParseChat(chatJson) : null;
        var chatType = ParseChatType(fields);
        var chatInstance = GetOptional(fields, ChatInstanceField);
        var queryId = GetOptional(fields, QueryIdField);
        var startParam = GetOptional(fields, StartParamField);
        var canSendAfter = ParseCanSendAfter(fields);
        var signature = GetOptional(fields, SignatureField);
        var userId = user is null ? (UserId?)null : new UserId(user.Id);

        return new WebAppInitData
        {
            User = user,
            UserId = userId,
            Receiver = receiver,
            Chat = chat,
            ChatType = chatType,
            ChatInstance = chatInstance,
            QueryId = queryId,
            StartParam = startParam,
            CanSendAfter = canSendAfter,
            Signature = signature,
            AuthDate = authDate,
            Fields = new ReadOnlyDictionary<string, string>(
                new Dictionary<string, string>(fields, StringComparer.Ordinal))
        };
    }

    private static Dictionary<string, string> ParseFields(string initData, out string hash)
    {
        var fields = new Dictionary<string, string>(StringComparer.Ordinal);
        string? providedHash = null;
        var pairs = initData.Split('&', StringSplitOptions.RemoveEmptyEntries);

        if (pairs.Length == 0)
        {
            throw new InvalidDataException("The Mini App initData is empty.");
        }

        foreach (var pair in pairs)
        {
            var separator = pair.IndexOf('=');

            if (separator <= 0)
            {
                throw new InvalidDataException("The Mini App initData contains a malformed field.");
            }

            var key = WebUtility.UrlDecode(pair[..separator]);
            var value = WebUtility.UrlDecode(pair[(separator + 1)..]);

            if (key.Length == 0)
            {
                throw new InvalidDataException("The Mini App initData contains an empty field name.");
            }

            if (string.Equals(key, HashField, StringComparison.Ordinal))
            {
                if (providedHash is not null)
                {
                    throw new InvalidDataException("The Mini App initData contains more than one hash.");
                }

                providedHash = value;

                continue;
            }

            if (!fields.TryAdd(key, value))
            {
                throw new InvalidDataException(
                    string.Create(CultureInfo.InvariantCulture, $"The Mini App initData repeats the field '{key}'."));
            }
        }

        if (string.IsNullOrWhiteSpace(providedHash))
        {
            throw new InvalidDataException("The Mini App initData carries no hash.");
        }

        hash = providedHash;

        return fields;
    }

    private static string BuildDataCheckString(Dictionary<string, string> fields)
    {
        var builder = new StringBuilder();
        var ordered = fields.OrderBy(static pair => pair.Key, StringComparer.Ordinal);
        var first = true;

        foreach (var pair in ordered)
        {
            if (!first)
            {
                builder.Append('\n');
            }

            builder.Append(pair.Key);
            builder.Append('=');
            builder.Append(pair.Value);
            first = false;
        }

        return builder.ToString();
    }

    private static byte[] ParseHash(string hash)
    {
        if (hash.Length != 64)
        {
            throw new InvalidDataException("The Mini App initData hash is invalid.");
        }

        try
        {
            return Convert.FromHexString(hash);
        }
        catch (FormatException)
        {
            throw new InvalidDataException("The Mini App initData hash is invalid.");
        }
    }

    private static DateTimeOffset ParseAuthDate(Dictionary<string, string> fields)
    {
        if (!fields.TryGetValue(AuthDateField, out var value)
            || !long.TryParse(value, NumberStyles.None, CultureInfo.InvariantCulture, out var seconds))
        {
            throw new InvalidDataException("The Mini App initData carries no valid auth_date.");
        }

        try
        {
            return DateTimeOffset.FromUnixTimeSeconds(seconds);
        }
        catch (ArgumentOutOfRangeException)
        {
            throw new InvalidDataException("The Mini App initData carries no valid auth_date.");
        }
    }

    private static User ParseUser(string userJson, string fieldName)
    {
        try
        {
            var user = JsonSerializer.Deserialize(userJson, JsonBotSerializerContext.Default.User);

            if (user is null || user.Id <= 0)
            {
                throw new InvalidDataException(
                    string.Create(
                        CultureInfo.InvariantCulture,
                        $"The Mini App initData carries an invalid {fieldName}."));
            }

            return user;
        }
        catch (JsonException)
        {
            throw new InvalidDataException(
                string.Create(
                    CultureInfo.InvariantCulture,
                    $"The Mini App initData carries an invalid {fieldName}."));
        }
    }

    private static Chat ParseChat(string chatJson)
    {
        try
        {
            var chat = JsonSerializer.Deserialize(chatJson, JsonBotSerializerContext.Default.Chat);

            if (chat is null || chat.Id == 0)
            {
                throw new InvalidDataException("The Mini App initData carries an invalid chat.");
            }

            return chat;
        }
        catch (JsonException)
        {
            throw new InvalidDataException("The Mini App initData carries an invalid chat.");
        }
    }

    private static ChatType? ParseChatType(Dictionary<string, string> fields)
    {
        if (!fields.TryGetValue(ChatTypeField, out var value))
        {
            return null;
        }

        if (!Enum.TryParse<ChatType>(value, ignoreCase: true, out var chatType) || !Enum.IsDefined(chatType))
        {
            throw new InvalidDataException("The Mini App initData carries an invalid chat_type.");
        }

        return chatType;
    }

    private static long? ParseCanSendAfter(Dictionary<string, string> fields)
    {
        if (!fields.TryGetValue(CanSendAfterField, out var value))
        {
            return null;
        }

        if (!long.TryParse(value, NumberStyles.None, CultureInfo.InvariantCulture, out var seconds) || seconds < 0)
        {
            throw new InvalidDataException("The Mini App initData carries an invalid can_send_after.");
        }

        return seconds;
    }

    private static string? GetOptional(Dictionary<string, string> fields, string key)
    {
        return fields.TryGetValue(key, out var value) && !string.IsNullOrWhiteSpace(value) ? value : null;
    }
}
