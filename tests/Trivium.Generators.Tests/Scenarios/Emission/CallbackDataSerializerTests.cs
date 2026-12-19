using System.Globalization;
using System.Reflection;
using System.Text.Json;

namespace Trivium.Generators.Tests.Scenarios.Emission;

public sealed class CallbackDataSerializerTests
{
    [Fact]
    public void Encode_WhenThePayloadIsARecord_WritesTheVersionAndCompactMembers()
    {
        // Arrange
        const string source = """
            [CallbackData]
            internal sealed partial record MenuCallback(string Id, int Page, bool Hidden, MenuKind Kind);

            internal enum MenuKind
            {
                None,
                Settings
            }

            internal static class Probe
            {
                internal static string Encode(string id, int page, bool hidden, int kind)
                {
                    return Trivium.Generated.TriviumCallbackDataSerializer.Encode(
                        new MenuCallback(id, page, hidden, (MenuKind)kind));
                }
            }
            """;

        // Act
        var assembly = Compile(source);
        var encode = CreateProbe<Func<string, int, bool, int, string>>(assembly, "Encode");
        var encoded = encode("menu", 3, true, 1);

        // Assert
        using var document = JsonDocument.Parse(encoded);
        var root = document.RootElement;
        var members = root
            .EnumerateObject()
            .Where(static property => property.Name != "v")
            .ToArray();

        Assert.Equal(1, root.GetProperty("v").GetInt32());
        Assert.Equal(4, members.Length);
        Assert.All(members, static property => Assert.True(property.Name.Length >= 3));
        Assert.Contains(
            members,
            static property => property.Value.ValueKind == JsonValueKind.String
                && property.Value.GetString() == "menu");

        Assert.Contains(
            members,
            static property => property.Value.ValueKind == JsonValueKind.Number
                && property.Value.GetInt32() == 3);

        Assert.Contains(members, static property => property.Value.ValueKind == JsonValueKind.True);
        Assert.Contains(
            members,
            static property => property.Value.ValueKind == JsonValueKind.Number
                && property.Value.GetInt32() == 1);
    }

    [Fact]
    public void Encode_WhenThePayloadIsAClass_WritesItsSettableMembers()
    {
        // Arrange
        const string source = """
            [CallbackData]
            internal sealed partial class MenuCallback
            {
                public string? Id { get; init; }
                public int Page { get; init; }
            }

            internal static class Probe
            {
                internal static string Encode(string id, int page)
                {
                    var payload = new MenuCallback
                    {
                        Id = id,
                        Page = page
                    };

                    return Trivium.Generated.TriviumCallbackDataSerializer.Encode(payload);
                }
            }
            """;

        // Act
        var assembly = Compile(source);
        var encode = CreateProbe<Func<string, int, string>>(assembly, "Encode");
        var encoded = encode("menu", 3);

        // Assert
        using var document = JsonDocument.Parse(encoded);
        var root = document.RootElement;

        Assert.Equal(1, root.GetProperty("v").GetInt32());
        Assert.Contains(
            root.EnumerateObject(),
            static property => property.Value.ValueKind == JsonValueKind.String
                && property.Value.GetString() == "menu");

        Assert.Contains(
            root.EnumerateObject(),
            static property => property.Value.ValueKind == JsonValueKind.Number
                && property.Value.GetInt32() == 3);
    }

    [Fact]
    public void Encode_WhenTheVersionIsDeclared_WritesIt()
    {
        // Arrange
        const string source = """
            [CallbackData(Version = 2)]
            internal sealed partial record MenuCallback(string Id);

            internal static class Probe
            {
                internal static string Encode(string id)
                {
                    return Trivium.Generated.TriviumCallbackDataSerializer.Encode(new MenuCallback(id));
                }
            }
            """;

        // Act
        var assembly = Compile(source);
        var encode = CreateProbe<Func<string, string>>(assembly, "Encode");
        var encoded = encode("menu");

        // Assert
        using var document = JsonDocument.Parse(encoded);

        Assert.Equal(2, document.RootElement.GetProperty("v").GetInt32());
    }

    [Fact]
    public void Encode_WhenTheMemberDeclaresAJsonPropertyName_UsesThatKey()
    {
        // Arrange
        const string source = """
            using System.Text.Json.Serialization;

            [CallbackData]
            internal sealed partial record MenuCallback(
                [property: JsonPropertyName("id")] string Id);

            internal static class Probe
            {
                internal static string Encode(string id)
                {
                    return Trivium.Generated.TriviumCallbackDataSerializer.Encode(new MenuCallback(id));
                }
            }
            """;

        // Act
        var assembly = Compile(source);
        var encode = CreateProbe<Func<string, string>>(assembly, "Encode");
        var encoded = encode("menu");

        // Assert
        Assert.Contains("\"id\":\"menu\"", encoded, StringComparison.Ordinal);
    }

    [Fact]
    public void Encode_WhenThePayloadExceedsTheLimit_ThrowsTheTypedException()
    {
        // Arrange
        const string source = """
            [CallbackData]
            internal sealed partial record MenuCallback(string Id);

            internal static class Probe
            {
                internal static string Encode(string id)
                {
                    try
                    {
                        Trivium.Generated.TriviumCallbackDataSerializer.Encode(new MenuCallback(id));

                        return "encoded";
                    }
                    catch (global::Trivium.Exceptions.CallbackDataTooLargeException exception)
                    {
                        return exception.EncodedLength.ToString(global::System.Globalization.CultureInfo.InvariantCulture);
                    }
                }
            }
            """;

        // Act
        var assembly = Compile(source);
        var encode = CreateProbe<Func<string, string>>(assembly, "Encode");
        var result = encode(new string('a', 100));

        // Assert
        Assert.True(int.Parse(result, CultureInfo.InvariantCulture) > 64);
    }

    [Fact]
    public void TryDecode_WhenThePayloadRoundTrips_ReturnsIt()
    {
        // Arrange
        const string source = """
            [CallbackData]
            internal sealed partial record MenuCallback(string Id, int Page, bool Hidden, MenuKind Kind);

            internal enum MenuKind
            {
                None,
                Settings
            }

            internal static class Probe
            {
                internal static string Encode(string id, int page, bool hidden, int kind)
                {
                    return Trivium.Generated.TriviumCallbackDataSerializer.Encode(
                        new MenuCallback(id, page, hidden, (MenuKind)kind));
                }

                internal static string RoundTrip(string id, int page, bool hidden, int kind)
                {
                    var encoded = Encode(id, page, hidden, kind);
                    var result = Trivium.Generated.TriviumCallbackDataSerializer.TryDecodeMenuCallback(encoded);

                    return result.Payload is { } payload
                        ? payload.Id + ":" + payload.Page + ":" + payload.Hidden + ":" + (int)payload.Kind
                        : "fail:" + result.Failure;
                }

                internal static string Decode(string data)
                {
                    var result = Trivium.Generated.TriviumCallbackDataSerializer.TryDecodeMenuCallback(data);

                    return result.Succeeded ? "ok" : result.Failure.ToString();
                }
            }
            """;

        // Act
        var assembly = Compile(source);
        var encode = CreateProbe<Func<string, int, bool, int, string>>(assembly, "Encode");
        var roundTrip = CreateProbe<Func<string, int, bool, int, string>>(assembly, "RoundTrip");
        var decode = CreateProbe<Func<string, string>>(assembly, "Decode");
        var encoded = encode("menu", 3, true, 1);
        var tampered = encoded.Replace("\"v\":1", "\"v\":2", StringComparison.Ordinal);
        var extended = string.Concat(encoded.AsSpan(0, encoded.Length - 1), ",\"zzz\":1}");

        // Assert
        Assert.Equal("menu:3:True:1", roundTrip("menu", 3, true, 1));
        Assert.Equal("UnsupportedVersion", decode(tampered));
        Assert.Equal("Malformed", decode("not json"));
        Assert.Equal("Malformed", decode("{}"));
        Assert.Equal("ok", decode(extended));
    }

    [Fact]
    public void TryDecode_WhenThePayloadIsAClass_ReconstructsIt()
    {
        // Arrange
        const string source = """
            [CallbackData]
            internal sealed partial class MenuCallback
            {
                public string? Id { get; init; }
                public int Page { get; init; }
            }

            internal static class Probe
            {
                internal static string RoundTrip(string id, int page)
                {
                    var encoded = Trivium.Generated.TriviumCallbackDataSerializer.Encode(
                        new MenuCallback
                        {
                            Id = id,
                            Page = page
                        });

                    var result = Trivium.Generated.TriviumCallbackDataSerializer.TryDecodeMenuCallback(encoded);

                    return result.Payload is { } payload
                        ? payload.Id + ":" + payload.Page
                        : "fail:" + result.Failure;
                }
            }
            """;

        // Act
        var assembly = Compile(source);
        var roundTrip = CreateProbe<Func<string, int, string>>(assembly, "RoundTrip");

        // Assert
        Assert.Equal("menu:3", roundTrip("menu", 3));
    }

    [Fact]
    public void TryDecode_WhenTheKeyIsOverridden_ReadsIt()
    {
        // Arrange
        const string source = """
            using System.Text.Json.Serialization;

            [CallbackData]
            internal sealed partial record MenuCallback(
                [property: JsonPropertyName("id")] string Id);

            internal static class Probe
            {
                internal static string RoundTrip(string id)
                {
                    var encoded = Trivium.Generated.TriviumCallbackDataSerializer.Encode(new MenuCallback(id));
                    var result = Trivium.Generated.TriviumCallbackDataSerializer.TryDecodeMenuCallback(encoded);

                    return result.Payload is { } payload ? payload.Id : "fail:" + result.Failure;
                }
            }
            """;

        // Act
        var assembly = Compile(source);
        var roundTrip = CreateProbe<Func<string, string>>(assembly, "RoundTrip");

        // Assert
        Assert.Equal("menu", roundTrip("menu"));
    }

    [Fact]
    public void TryDecode_WhenANullableStringIsNullOrMissing_ReturnsNull()
    {
        // Arrange
        const string source = """
            [CallbackData]
            internal sealed partial record MenuCallback(string? Id);

            internal static class Probe
            {
                internal static string RoundTripNull()
                {
                    var encoded = Trivium.Generated.TriviumCallbackDataSerializer.Encode(new MenuCallback(null));
                    var result = Trivium.Generated.TriviumCallbackDataSerializer.TryDecodeMenuCallback(encoded);

                    return result.Payload is { } payload ? (payload.Id ?? "null") : "fail:" + result.Failure;
                }

                internal static string DecodeMissing()
                {
                    var result = Trivium.Generated.TriviumCallbackDataSerializer.TryDecodeMenuCallback("{\"v\":1}");

                    return result.Payload is { } payload ? (payload.Id ?? "null") : "fail:" + result.Failure;
                }
            }
            """;

        // Act
        var assembly = Compile(source);
        var roundTripNull = CreateProbe<Func<string>>(assembly, "RoundTripNull");
        var decodeMissing = CreateProbe<Func<string>>(assembly, "DecodeMissing");

        // Assert
        Assert.Equal("null", roundTripNull());
        Assert.Equal("null", decodeMissing());
    }

    [Fact]
    public void TryDecode_WhenThePayloadContainsUnicode_RoundTrips()
    {
        // Arrange
        const string source = """
            [CallbackData]
            internal sealed partial record MenuCallback(string Id);

            internal static class Probe
            {
                internal static string RoundTrip(string id)
                {
                    var encoded = Trivium.Generated.TriviumCallbackDataSerializer.Encode(new MenuCallback(id));
                    var result = Trivium.Generated.TriviumCallbackDataSerializer.TryDecodeMenuCallback(encoded);

                    return result.Payload is { } payload ? payload.Id : "fail:" + result.Failure;
                }
            }
            """;

        // Act
        var assembly = Compile(source);
        var roundTrip = CreateProbe<Func<string, string>>(assembly, "RoundTrip");

        // Assert
        Assert.Equal("héllo 😀", roundTrip("héllo 😀"));
    }

    private static Assembly Compile(string source)
    {
        var run = GeneratorTestHost.Run(source);

        Assert.Empty(run.CompilationErrors);

        var serializer = GeneratorTestHost.GetGeneratedSource(run, "TriviumCallbackDataSerializer.g.cs");

        Assert.Contains("Encode(", serializer, StringComparison.Ordinal);

        using var stream = new MemoryStream();
        var result = run.Compilation.Emit(stream);

        Assert.True(result.Success, string.Join(Environment.NewLine, result.Diagnostics));

        return Assembly.Load(stream.ToArray());
    }

    private static T CreateProbe<T>(Assembly assembly, string methodName)
        where T : Delegate
    {
        var probe = assembly.GetType("Probe", throwOnError: true);
        Assert.NotNull(probe);

        var method = probe.GetMethod(
            methodName,
            BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public);

        Assert.NotNull(method);

        return method.CreateDelegate<T>();
    }
}
