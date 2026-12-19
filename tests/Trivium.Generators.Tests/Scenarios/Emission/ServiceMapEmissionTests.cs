namespace Trivium.Generators.Tests.Scenarios.Emission;

public sealed class ServiceMapEmissionTests
{
    [Fact]
    public void GeneratedSource_RegistersEachInstanceHandlerClassOnce()
    {
        // Arrange
        const string source = """
            [BotController]
            internal sealed class Admin
            {
                [MessageCommand("/ban")]
                [CommandDescription("Ban")]
                public Task Ban(TriviumContext ctx, CancellationToken ct)
                {
                    return Task.CompletedTask;
                }

                [MessageCommand("/kick")]
                [CommandDescription("Kick")]
                public Task Kick(TriviumContext ctx, CancellationToken ct)
                {
                    return Task.CompletedTask;
                }
            }

            [BotController]
            internal sealed class Shop
            {
                [MessageCommand("/buy")]
                [CommandDescription("Buy")]
                public Task Buy(TriviumContext ctx, CancellationToken ct)
                {
                    return Task.CompletedTask;
                }
            }

            [BotController]
            internal static class StaticController
            {
                [MessageCommand("/start")]
                [CommandDescription("Start")]
                public static Task Start(TriviumContext ctx, CancellationToken ct)
                {
                    return Task.CompletedTask;
                }
            }
            """;

        // Act
        var run = GeneratorTestHost.Run(source);
        var generated = GetServiceMap(run);

        // Assert
        Assert.Empty(run.CompilationErrors);

        Assert.Equal(1, CountOccurrences(generated, "AddScoped<global::Admin>"));
        Assert.Equal(1, CountOccurrences(generated, "AddScoped<global::Shop>"));
        Assert.DoesNotContain("AddScoped<global::StaticController>", generated, StringComparison.Ordinal);
        Assert.Equal(2, CountOccurrences(generated, "AddScoped<"));

        var admin = generated.IndexOf("AddScoped<global::Admin>", StringComparison.Ordinal);
        var shop = generated.IndexOf("AddScoped<global::Shop>", StringComparison.Ordinal);

        Assert.True(admin < shop, "the registrations must be ordered by class name");
    }

    [Fact]
    public void GeneratedSource_WithoutInstanceHandlers_StillDeclaresTheRegistration()
    {
        // Arrange
        const string source = """
            [BotController]
            internal static class SampleController
            {
                [MessageCommand("/start")]
                [CommandDescription("Start")]
                public static Task Start(TriviumContext ctx, CancellationToken ct)
                {
                    return Task.CompletedTask;
                }
            }
            """;

        // Act
        var run = GeneratorTestHost.Run(source);
        var generated = GetServiceMap(run);

        // Assert
        Assert.Empty(run.CompilationErrors);
        Assert.Contains("internal static class TriviumServiceMap", generated, StringComparison.Ordinal);
        Assert.Contains("internal static void Register(", generated, StringComparison.Ordinal);
        Assert.Contains("ThrowIfNull(services)", generated, StringComparison.Ordinal);
        Assert.DoesNotContain("AddScoped<", generated, StringComparison.Ordinal);
    }

    [Fact]
    public void GeneratedSource_UsesTheDeclaredLifetime()
    {
        // Arrange
        const string source = """
            [BotController]
            [ControllerLifetime(ServiceLifetime.Singleton)]
            internal sealed class Status
            {
                [MessageCommand("/status")]
                [CommandDescription("Status")]
                public Task Show(TriviumContext ctx, CancellationToken ct)
                {
                    return Task.CompletedTask;
                }
            }

            [BotController]
            [ControllerLifetime(ServiceLifetime.Transient)]
            internal sealed class Shop
            {
                [MessageCommand("/buy")]
                [CommandDescription("Buy")]
                public Task Buy(TriviumContext ctx, CancellationToken ct)
                {
                    return Task.CompletedTask;
                }
            }

            [BotController]
            internal sealed class Admin
            {
                [MessageCommand("/ban")]
                [CommandDescription("Ban")]
                public Task Ban(TriviumContext ctx, CancellationToken ct)
                {
                    return Task.CompletedTask;
                }
            }
            """;

        // Act
        var run = GeneratorTestHost.Run(source);
        var generated = GetServiceMap(run);

        // Assert
        Assert.Empty(run.CompilationErrors);
        Assert.Contains("AddSingleton<global::Status>", generated, StringComparison.Ordinal);
        Assert.Contains("AddTransient<global::Shop>", generated, StringComparison.Ordinal);
        Assert.Contains("AddScoped<global::Admin>", generated, StringComparison.Ordinal);
    }

    private static string GetServiceMap(GeneratorRun run)
    {
        return GeneratorTestHost.GetGeneratedSource(run, "TriviumServiceMap.g.cs");
    }

    private static int CountOccurrences(string text, string value)
    {
        var count = 0;

        for (var position = text.IndexOf(value, StringComparison.Ordinal);
            position >= 0;
            position = text.IndexOf(value, position + value.Length, StringComparison.Ordinal))
        {
            count++;
        }

        return count;
    }
}
