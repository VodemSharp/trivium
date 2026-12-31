using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using Telegram.Bot.Types;
using Trivium.Docs.Snippets.Concepts;
using Trivium.Docs.Snippets.Cookbook;
using Trivium.Docs.Snippets.Hosting;
using Trivium.Docs.Snippets.Preview;
using Trivium.Docs.Snippets.Quickstart;
using Trivium.Hosting.Configuration;
using Xunit;

namespace Trivium.Docs.Snippets;

public sealed class SnippetCatalogTests
{
    private static readonly Regex _snippetTagPattern = new("<Snippet\\b[^>]*>", RegexOptions.Compiled);

    private static readonly Regex _fileAttributePattern = new("\\bfile=\"([^\"]+)\"", RegexOptions.Compiled);

    private static readonly Regex _regionAttributePattern = new("\\bregion=\"([^\"]+)\"", RegexOptions.Compiled);

    private static readonly Regex _rawImportPattern = new(
        "[\"'][^\"']*/([A-Za-z0-9_.-]+\\.cs)\\?raw[\"']",
        RegexOptions.Compiled);

    [Fact]
    public void EnsureSnippetCatalogMatchesPages()
    {
        var references = CreateSnippetReferences();

        Assert.NotEmpty(references);

        var root = FindRepositoryRoot();
        var snippets = Directory
            .EnumerateFiles(Path.Combine(root, "site", "snippets"), "*.cs", SearchOption.AllDirectories)
            .Where(static path => !IsBuildOutput(path)
                && !string.Equals(Path.GetFileName(path), "SnippetCatalogTests.cs", StringComparison.Ordinal))
            .ToDictionary(static path => Path.GetFileName(path), File.ReadAllText, StringComparer.Ordinal);

        var referenced = new HashSet<string>(StringComparer.Ordinal);

        foreach (var vueFile in Directory.EnumerateFiles(
                     Path.Combine(root, "site", "app"),
                     "*.vue",
                     SearchOption.AllDirectories))
        {
            var text = File.ReadAllText(vueFile);
            var relativeFile = Path.GetRelativePath(root, vueFile).Replace('\\', '/');

            foreach (Match tagMatch in _snippetTagPattern.Matches(text))
            {
                var tag = tagMatch.Value;
                var fileMatch = _fileAttributePattern.Match(tag);

                if (!fileMatch.Success)
                {
                    continue;
                }

                var file = fileMatch.Groups[1].Value;

                if (!snippets.TryGetValue(file, out var source))
                {
                    throw new InvalidOperationException($"{relativeFile} references unknown snippet {file}.");
                }

                referenced.Add(file);

                var regionMatch = _regionAttributePattern.Match(tag);

                if (!regionMatch.Success)
                {
                    continue;
                }

                var region = regionMatch.Groups[1].Value;
                var regionPattern = $@"(?m)^\s*#region\s+{Regex.Escape(region)}\s*$";

                if (!Regex.IsMatch(source, regionPattern, RegexOptions.CultureInvariant))
                {
                    throw new InvalidOperationException($"{file} is missing region {region}.");
                }
            }

            foreach (Match rawImport in _rawImportPattern.Matches(text))
            {
                var file = rawImport.Groups[1].Value;

                if (snippets.ContainsKey(file))
                {
                    referenced.Add(file);
                }
            }
        }

        var missing = snippets.Keys
            .Where(file => !referenced.Contains(file))
            .Order(StringComparer.Ordinal)
            .ToArray();

        Assert.Empty(missing);
    }

    private static object[] CreateSnippetReferences()
    {
        var options = new AdminOptions
        {
            OwnerUserId = 1
        };

        var guard = new OwnerOnlyAttribute();
        var sampleOptions = new SampleOptions
        {
            Token = "100:token",
            Username = "sample_bot",
            WebhookSecret = "secret"
        };

        var services = new ServiceCollection();

        HostConfiguration.AddResilience(services);
        HostConfiguration.AddTelemetry(services);
        LocalizationRegistration.Register(services);

        var botBuilder = new BotBuilder();

        WebhookConfiguration.ConfigureRotation(botBuilder);
        WebhookConfiguration.ConfigureManagement(botBuilder);
        TestingExamples.CreateSampleUpdates();

        var order = new PreviewOrder(1);
        var references = new object[]
        {
            typeof(AuditMiddleware),
            typeof(HostingExamples),
            typeof(LocalizationExamples),
            typeof(MultiBotExamples),
            typeof(QuickstartExamples),
            (Action<WebApplicationBuilder, WebApplication>)HostingExamples.ConfigureWebhook,
            (Action<WebApplicationBuilder, WebApplication>)HostingExamples.ConfigureHealth,
            (Action<WebApplicationBuilder, WebApplication>)HostingExamples.ConfigureHealthEndpoint,
            (Action<WebApplicationBuilder>)HostingExamples.ConfigureRateLimiting,
            (Func<WebApplicationBuilder, WebApplication>)HostingExamples.MapWebhookEndpoints,
            (Action<IServiceCollection, string>)HostConfiguration.AddPollingBot,
            (Action<IServiceCollection, string, string>)HostConfiguration.AddWebhookBot,
            (Action<IServiceCollection>)LocalizationRegistration.Register,
            (Action<IEndpointRouteBuilder>)WebhookConfiguration.MapWithHostFeatures,
            (Action<TriviumBuilder, string>)LocalizationExamples.ConfigureSync,
            (Action<TriviumBuilder, string, string>)MultiBotExamples.ConfigureBots,
            (Action<IServiceCollection, string, string>)MultiBotRegistration.Register,
            (Func<string[], Task>)QuickstartExamples.RunPollingAsync,
            (Func<string[], Task>)QuickstartExamples.RunWebhookAsync,
            (Func<TriviumContext, ChatId, PreviewOrder, CancellationToken, Task<Message>>)ProductPreviewController
                .SendInvoiceAsync,
            order
        };

        Assert.Equal(1, options.OwnerUserId);
        Assert.NotNull(guard);
        Assert.Equal("sample_bot", sampleOptions.Username);

        return references;
    }

    private static string FindRepositoryRoot()
    {
        var current = new DirectoryInfo(AppContext.BaseDirectory);

        while (current is not null)
        {
            if (File.Exists(Path.Combine(current.FullName, "Trivium.slnx")))
            {
                return current.FullName;
            }

            current = current.Parent;
        }

        throw new InvalidOperationException("Could not find Trivium.slnx above the test output directory.");
    }

    private static bool IsBuildOutput(string path)
    {
        var separator = Path.DirectorySeparatorChar;

        return path.Contains($"{separator}bin{separator}", StringComparison.Ordinal)
            || path.Contains($"{separator}obj{separator}", StringComparison.Ordinal);
    }
}
