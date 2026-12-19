using System.Net;
using System.Security.Cryptography;
using System.Text;
using Microsoft.Extensions.Time.Testing;
using Telegram.Bot.Types.Enums;
using Trivium.Identifiers;
using Trivium.WebApps;

namespace Trivium.Tests.Scenarios.Core.WebApps;

public sealed class WebAppInitDataValidatorTests
{
    private const string BotToken = "123456:telegram-bot-token";
    private const long AuthDateSeconds = 1767225600;

    [Fact]
    public void Validate_WithAValidSignature_ReturnsTheDecodedFields()
    {
        // Arrange
        var clock = new FakeTimeProvider(DateTimeOffset.FromUnixTimeSeconds(AuthDateSeconds));
        var initData = CreateInitData(
            fields:
            [
                new Field("query_id", "AAHdF6IQAAAAAN0XohDhrOrc"),
                new Field("user", """{"id":42,"first_name":"Tester","username":"tester"}"""),
                new Field("start_param", "promo & invite")
            ]);

        // Act
        var actual = WebAppInitDataValidator.Validate(
            initData,
            BotToken,
            TimeSpan.FromMinutes(5),
            clock);

        // Assert
        Assert.NotNull(actual.User);
        Assert.Equal(42, actual.User.Id);
        Assert.Equal("Tester", actual.User.FirstName);
        Assert.Equal("tester", actual.User.Username);
        Assert.Equal(new UserId(42), actual.UserId);
        Assert.Equal("AAHdF6IQAAAAAN0XohDhrOrc", actual.QueryId);
        Assert.Equal(DateTimeOffset.FromUnixTimeSeconds(AuthDateSeconds), actual.AuthDate);
        Assert.Equal("promo & invite", actual.Fields["start_param"]);
        Assert.Equal("""{"id":42,"first_name":"Tester","username":"tester"}""", actual.Fields["user"]);
        Assert.False(actual.Fields.ContainsKey("hash"));
    }

    [Fact]
    public void Validate_WithTypedFields_ReturnsTheParsedTelegramObjectsAndValues()
    {
        // Arrange
        var clock = new FakeTimeProvider(DateTimeOffset.FromUnixTimeSeconds(AuthDateSeconds));
        var initData = CreateInitData(
            fields:
            [
                new Field("user", """{"id":42,"first_name":"Tester","username":"tester"}"""),
                new Field("receiver", """{"id":43,"first_name":"Receiver"}"""),
                new Field("chat", """{"id":-1001,"type":"supergroup","title":"Test group"}"""),
                new Field("chat_type", "supergroup"),
                new Field("chat_instance", "chat-instance"),
                new Field("start_param", "promo"),
                new Field("can_send_after", "30"),
                new Field("signature", "third-party-signature")
            ]);

        // Act
        var actual = WebAppInitDataValidator.Validate(initData, BotToken, TimeSpan.FromMinutes(5), clock);

        // Assert
        Assert.NotNull(actual.Receiver);
        Assert.Equal(43, actual.Receiver.Id);
        Assert.Equal("Receiver", actual.Receiver.FirstName);
        Assert.NotNull(actual.Chat);
        Assert.Equal(-1001, actual.Chat.Id);
        Assert.Equal("Test group", actual.Chat.Title);
        Assert.Equal(ChatType.Supergroup, actual.ChatType);
        Assert.Equal("chat-instance", actual.ChatInstance);
        Assert.Equal("promo", actual.StartParam);
        Assert.Equal(30L, actual.CanSendAfter);
        Assert.Equal("third-party-signature", actual.Signature);
    }

    [Fact]
    public void Validate_WhenTheAgeIsWithinTheLimit_Succeeds()
    {
        // Arrange
        var clock = new FakeTimeProvider(DateTimeOffset.FromUnixTimeSeconds(AuthDateSeconds + 299));
        var initData = CreateInitData();

        // Act
        var actual = WebAppInitDataValidator.Validate(initData, BotToken, TimeSpan.FromMinutes(5), clock);

        // Assert
        Assert.Equal(DateTimeOffset.FromUnixTimeSeconds(AuthDateSeconds), actual.AuthDate);
    }

    [Fact]
    public void Validate_WhenThePayloadIsTampered_Throws()
    {
        // Arrange
        var clock = new FakeTimeProvider(DateTimeOffset.FromUnixTimeSeconds(AuthDateSeconds));
        var initData = CreateInitData(fields: [new Field("start_param", "promo")]);
        var tampered = initData.Replace("promo", "other", StringComparison.Ordinal);

        // Act
        var exception = Assert.Throws<InvalidDataException>(
            () => WebAppInitDataValidator.Validate(tampered, BotToken, TimeSpan.FromMinutes(5), clock));

        // Assert
        Assert.Contains("signature", exception.Message);
    }

    [Fact]
    public void Validate_WithAnotherBotToken_Throws()
    {
        // Arrange
        var clock = new FakeTimeProvider(DateTimeOffset.FromUnixTimeSeconds(AuthDateSeconds));
        var initData = CreateInitData();

        // Act
        var exception = Assert.Throws<InvalidDataException>(
            () => WebAppInitDataValidator.Validate(initData, "999:other-token", TimeSpan.FromMinutes(5), clock));

        // Assert
        Assert.Contains("signature", exception.Message);
    }

    [Fact]
    public void Validate_WhenThePayloadIsExpired_Throws()
    {
        // Arrange
        var clock = new FakeTimeProvider(DateTimeOffset.FromUnixTimeSeconds(AuthDateSeconds + 301));
        var initData = CreateInitData();

        // Act
        var exception = Assert.Throws<InvalidDataException>(
            () => WebAppInitDataValidator.Validate(initData, BotToken, TimeSpan.FromMinutes(5), clock));

        // Assert
        Assert.Contains("expired", exception.Message);
    }

    [Fact]
    public void Validate_WhenAuthDateIsInTheFuture_Throws()
    {
        // Arrange
        var clock = new FakeTimeProvider(DateTimeOffset.FromUnixTimeSeconds(AuthDateSeconds));
        var initData = CreateInitData(authDateSeconds: AuthDateSeconds + 60);

        // Act
        var exception = Assert.Throws<InvalidDataException>(
            () => WebAppInitDataValidator.Validate(initData, BotToken, TimeSpan.FromMinutes(5), clock));

        // Assert
        Assert.Contains("future", exception.Message);
    }

    [Fact]
    public void Validate_WithoutHash_Throws()
    {
        // Arrange
        var clock = new FakeTimeProvider(DateTimeOffset.FromUnixTimeSeconds(AuthDateSeconds));
        var initData = CreateInitData();
        var withoutHash = initData[..initData.IndexOf("&hash=", StringComparison.Ordinal)];

        // Act
        var exception = Assert.Throws<InvalidDataException>(
            () => WebAppInitDataValidator.Validate(withoutHash, BotToken, TimeSpan.FromMinutes(5), clock));

        // Assert
        Assert.Contains("no hash", exception.Message);
    }

    [Theory]
    [InlineData("short")]
    [InlineData("zzzzzzzzzzzzzzzzzzzzzzzzzzzzzzzzzzzzzzzzzzzzzzzzzzzzzzzzzzzzzzzz")]
    public void Validate_WithAnInvalidHashFormat_Throws(string hash)
    {
        // Arrange
        var clock = new FakeTimeProvider(DateTimeOffset.FromUnixTimeSeconds(AuthDateSeconds));
        var initData = CreateInitData();
        var prefix = initData[..initData.IndexOf("&hash=", StringComparison.Ordinal)];

        // Act
        var exception = Assert.Throws<InvalidDataException>(
            () => WebAppInitDataValidator.Validate($"{prefix}&hash={hash}", BotToken, TimeSpan.FromMinutes(5), clock));

        // Assert
        Assert.Contains("hash", exception.Message);
    }

    [Fact]
    public void Validate_WithADuplicateField_Throws()
    {
        // Arrange
        var clock = new FakeTimeProvider(DateTimeOffset.FromUnixTimeSeconds(AuthDateSeconds));
        var initData = CreateInitData();

        // Act
        var exception = Assert.Throws<InvalidDataException>(
            () => WebAppInitDataValidator.Validate(
                $"{initData}&auth_date={AuthDateSeconds}",
                BotToken,
                TimeSpan.FromMinutes(5),
                clock));

        // Assert
        Assert.Contains("repeats", exception.Message);
    }

    [Fact]
    public void Validate_WithAMalformedField_Throws()
    {
        // Arrange
        var clock = new FakeTimeProvider(DateTimeOffset.FromUnixTimeSeconds(AuthDateSeconds));

        // Act
        var exception = Assert.Throws<InvalidDataException>(
            () => WebAppInitDataValidator.Validate("auth_date", BotToken, TimeSpan.FromMinutes(5), clock));

        // Assert
        Assert.Contains("malformed", exception.Message);
    }

    [Fact]
    public void Validate_WithAnInvalidUserPayload_Throws()
    {
        // Arrange
        var clock = new FakeTimeProvider(DateTimeOffset.FromUnixTimeSeconds(AuthDateSeconds));
        var initData = CreateInitData(fields: [new Field("user", """{"first_name":"Tester"}""")]);

        // Act
        var exception = Assert.Throws<InvalidDataException>(
            () => WebAppInitDataValidator.Validate(initData, BotToken, TimeSpan.FromMinutes(5), clock));

        // Assert
        Assert.Contains("invalid user", exception.Message);
    }

    [Fact]
    public void Validate_WithAMalformedUserJson_Throws()
    {
        // Arrange
        var clock = new FakeTimeProvider(DateTimeOffset.FromUnixTimeSeconds(AuthDateSeconds));
        var initData = CreateInitData(fields: [new Field("user", "{")]);

        // Act
        var exception = Assert.Throws<InvalidDataException>(
            () => WebAppInitDataValidator.Validate(initData, BotToken, TimeSpan.FromMinutes(5), clock));

        // Assert
        Assert.Contains("invalid user", exception.Message);
    }

    [Theory]
    [InlineData("receiver", """{"first_name":"Tester"}""", "invalid receiver")]
    [InlineData("chat", """{"type":"private"}""", "invalid chat")]
    [InlineData("chat_type", "planet", "invalid chat_type")]
    [InlineData("can_send_after", "-1", "invalid can_send_after")]
    public void Validate_WithAnInvalidTypedField_Throws(string fieldName, string value, string expectedMessage)
    {
        // Arrange
        var clock = new FakeTimeProvider(DateTimeOffset.FromUnixTimeSeconds(AuthDateSeconds));
        var initData = CreateInitData(fields: [new Field(fieldName, value)]);

        // Act
        var exception = Assert.Throws<InvalidDataException>(
            () => WebAppInitDataValidator.Validate(initData, BotToken, TimeSpan.FromMinutes(5), clock));

        // Assert
        Assert.Contains(expectedMessage, exception.Message);
    }

    [Fact]
    public void Validate_WithoutUserOrQueryId_ReturnsNullConvenienceValues()
    {
        // Arrange
        var clock = new FakeTimeProvider(DateTimeOffset.FromUnixTimeSeconds(AuthDateSeconds));
        var initData = CreateInitData(fields: [new Field("start_param", "promo")]);

        // Act
        var actual = WebAppInitDataValidator.Validate(initData, BotToken, TimeSpan.FromMinutes(5), clock);

        // Assert
        Assert.Null(actual.UserId);
        Assert.Null(actual.QueryId);
    }

    [Fact]
    public void Validate_WhenInitDataIsEmpty_Throws()
    {
        // Arrange
        var clock = new FakeTimeProvider(DateTimeOffset.FromUnixTimeSeconds(AuthDateSeconds));

        // Act
        var exception = Assert.Throws<ArgumentException>(
            () => WebAppInitDataValidator.Validate(" ", BotToken, TimeSpan.FromMinutes(5), clock));

        // Assert
        Assert.StartsWith("initData", exception.ParamName, StringComparison.Ordinal);
    }

    [Fact]
    public void Validate_WhenBotTokenIsEmpty_Throws()
    {
        // Arrange
        var clock = new FakeTimeProvider(DateTimeOffset.FromUnixTimeSeconds(AuthDateSeconds));

        // Act
        var exception = Assert.Throws<ArgumentException>(
            () => WebAppInitDataValidator.Validate("auth_date=1", " ", TimeSpan.FromMinutes(5), clock));

        // Assert
        Assert.StartsWith("botToken", exception.ParamName, StringComparison.Ordinal);
    }

    [Fact]
    public void Validate_WhenTimeProviderIsNull_Throws()
    {
        // Act
        var exception = Assert.Throws<ArgumentNullException>(
            () => WebAppInitDataValidator.Validate("auth_date=1", BotToken, TimeSpan.FromMinutes(5), null!));

        // Assert
        Assert.Equal("timeProvider", exception.ParamName);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void Validate_WhenMaxAgeIsNotPositive_Throws(int seconds)
    {
        // Arrange
        var clock = new FakeTimeProvider(DateTimeOffset.FromUnixTimeSeconds(AuthDateSeconds));

        // Act
        var exception = Assert.Throws<ArgumentOutOfRangeException>(
            () => WebAppInitDataValidator.Validate("auth_date=1", BotToken, TimeSpan.FromSeconds(seconds), clock));

        // Assert
        Assert.Equal("maxAge", exception.ParamName);
    }

    private static string CreateInitData(
        Field[]? fields = null,
        long? authDateSeconds = null)
    {
        var values = new Dictionary<string, string>(StringComparer.Ordinal)
        {
            ["auth_date"] = (authDateSeconds ?? AuthDateSeconds)
                .ToString(System.Globalization.CultureInfo.InvariantCulture)
        };

        foreach (var field in fields ?? [])
        {
            values[field.Name] = field.Value;
        }

        var dataCheckString = string.Join(
            '\n',
            values
                .OrderBy(static pair => pair.Key, StringComparer.Ordinal)
                .Select(static pair => $"{pair.Key}={pair.Value}"));

        var secretKey = HMACSHA256.HashData(
            "WebAppData"u8,
            Encoding.UTF8.GetBytes(BotToken));

        var hash = Convert.ToHexString(
            HMACSHA256.HashData(secretKey, Encoding.UTF8.GetBytes(dataCheckString))).ToLowerInvariant();

        var query = values
            .OrderBy(static pair => pair.Key, StringComparer.Ordinal)
            .Select(static pair => $"{WebUtility.UrlEncode(pair.Key)}={WebUtility.UrlEncode(pair.Value)}")
            .Append($"hash={hash}");

        return string.Join('&', query);
    }

    private sealed record Field(string Name, string Value);
}
