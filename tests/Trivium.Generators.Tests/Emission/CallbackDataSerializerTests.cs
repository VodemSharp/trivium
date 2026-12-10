using System.Globalization;
using System.Reflection;
using System.Text.Json;

namespace Trivium.Generators.Tests.Emission;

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
        var probe = assembly.GetType("Probe", throwOnError: true)!;
        var method = probe.GetMethod(
            methodName,
            BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public)!;

        return method.CreateDelegate<T>();
    }
}
