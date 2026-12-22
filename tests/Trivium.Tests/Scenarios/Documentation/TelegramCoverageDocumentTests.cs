using System.Text.RegularExpressions;
using Telegram.Bot.Types.Enums;
using Trivium.Routing.Attributes;
using Trivium.WebApps;

namespace Trivium.Tests.Scenarios.Documentation;

public sealed class TelegramCoverageDocumentTests
{
    private static readonly Regex _backtickToken = new("`([^`]+)`", RegexOptions.Compiled);

    private static readonly FeatureRow[] _expectedFeatures =
    [
        new("Business connections", "Routed, Typed, Passthrough"),
        new("Business messages", "Routed, Typed, Sample"),
        new("Business profile", "Passthrough, Sample"),
        new("Business gifts/stars", "Passthrough, Sample"),
        new("Business stories", "Passthrough, Sample"),
        new("Business checklists", "Passthrough, Sample"),
        new("Telegram Stars", "Passthrough, Helper (refund)"),
        new("Gifts", "Passthrough, Sample"),
        new("Unique gifts", "Passthrough, Sample"),
        new("Gift presentation", "Passthrough"),
        new("Stories", "Routed where applicable, Passthrough"),
        new("Checklists", "Typed where applicable, Passthrough"),
        new("Rich messages", "Helper (`SendHtml`/`EditHtml`), Passthrough"),
        new("Rich message buttons", "Passthrough"),
        new("HTML widgets", "Routed, Typed, Helper"),
        new("Shared widgets", "Routed, Typed, Helper"),
        new("Bot settings", "Passthrough"),
        new("Ephemeral messages", "Typed, Passthrough, Helper (reply)"),
        new("Guest mode", "Routed, Typed, Helper (answer), Sample"),
        new("Managed bots", "Routed, Typed, Passthrough"),
        new("Communities", "Typed service messages, Passthrough"),
        new("Suggested posts", "Typed service messages, Passthrough, Helper"),
        new("Direct messages in channels", "Typed, Passthrough"),
        new("Live photos", "Passthrough, Helper (send)"),
        new("Poll media", "Typed, Passthrough"),
        new("Polls 9.6/10.x", "Typed, Passthrough"),
        new("Reactions", "Routed, Typed, Helper"),
        new("Boosts", "Routed, Typed, Passthrough"),
        new("Paid media", "Routed, Typed, Passthrough"),
        new("Verification", "Passthrough, Helper"),
        new("Profile photos", "Passthrough"),
        new("Profile audios", "Passthrough"),
        new("First profile audio", "Passthrough"),
        new("Video qualities", "Passthrough"),
        new("Private-chat topics", "Typed, Passthrough"),
        new("Topic permissions", "Passthrough"),
        new("User rating", "Passthrough"),
        new("Personal chat messages", "Passthrough"),
        new("Emoji status", "Passthrough"),
        new("Member tags", "Passthrough, Typed"),
        new("Owner changes", "Typed, Passthrough"),
        new("Paid message price changes", "Typed, Passthrough"),
        new("Direct message price changes", "Typed, Passthrough"),
        new("Message drafts", "Routed, Typed, Passthrough"),
        new("Chat join request queries", "Routed (`ChatJoinRequest`), Helper, Passthrough"),
        new("Mini Apps", "Helper (validation), Passthrough"),
        new("Webhook management", "Helper (hosting), Typed options"),
        new("Command manifest", "Helper (sync; localized per language/scope)"),
        new("Custom emoji in buttons", "Passthrough"),
        new("Disabled buttons", "Passthrough"),
        new("Force reply in inline keyboards", "Passthrough"),
        new("Date/time entities", "Passthrough"),
        new("Poll option add/delete", "Typed, Passthrough"),
        new("Paid broadcasts", "Documentation only"),
        new("Bot-to-bot communication", "Documentation only"),
        new("Mini App device/secure storage", "N/A")
    ];

    [Fact]
    public void UpdateTypesTable_CoversEveryUpdateTypeWithADocumentedAttribute()
    {
        // Arrange
        var rows = ReadTable("## Update types");
        var expectedTypes = Enum.GetValues<UpdateType>()
            .Select(static type => type.ToString())
            .Order(StringComparer.Ordinal)
            .ToArray();

        var documentedTypes = new List<string>();

        // Act
        foreach (var row in rows)
        {
            Assert.Equal(6, row.Length);
            var typeName = TrimCode(row[1]);
            var attribute = ExtractAttribute(row[3]);
            documentedTypes.Add(typeName);

            var attributeType = typeof(UpdateHandlerAttribute).Assembly.GetType(
                $"Trivium.Routing.Attributes.{attribute}Attribute");

            Assert.NotNull(attributeType);
            Assert.Contains("Routed", row[4], StringComparison.Ordinal);
        }

        // Assert
        Assert.Equal(expectedTypes, documentedTypes.Order(StringComparer.Ordinal).ToArray());
        Assert.Equal(documentedTypes.Count, documentedTypes.Distinct(StringComparer.Ordinal).Count());
    }

    [Fact]
    public void FeatureMatrix_MatchesTheHandMaintainedTable()
    {
        // Arrange
        var rows = ReadTable("## Bot API 8–10 feature matrix");
        var actual = rows
            .Select(static row =>
            {
                Assert.Equal(3, row.Length);

                return new FeatureRow(row[0], row[2]);
            })
            .ToArray();

        // Assert
        Assert.Equal(_expectedFeatures, actual);

        foreach (var row in actual)
        {
            Assert.DoesNotContain("Not started", row.Support, StringComparison.OrdinalIgnoreCase);
            Assert.NotEmpty(row.Feature);
        }
    }

    [Fact]
    public void HelperSurfaceTable_NamesHelpersThatExist()
    {
        // Arrange
        var rows = ReadTable("## Helper surface");

        // Act
        foreach (var row in rows)
        {
            Assert.Equal(2, row.Length);

            foreach (Match match in _backtickToken.Matches(row[0]))
            {
                var token = match.Groups[1].Value;

                if (token.StartsWith("ctx.", StringComparison.Ordinal))
                {
                    var methodName = token["ctx.".Length..].TrimEnd('(', ')');
                    AssertMethodExists(methodName);
                }
                else if (token.EndsWith("Async", StringComparison.Ordinal)
                    && !token.Contains('.', StringComparison.Ordinal))
                {
                    AssertMethodExists(token.TrimEnd('(', ')'));
                }
                else if (token.StartsWith("WebAppInitDataValidator.", StringComparison.Ordinal))
                {
                    var methodName = token["WebAppInitDataValidator.".Length..].TrimEnd('(', ')');
                    Assert.NotNull(typeof(WebAppInitDataValidator).GetMethod(methodName));
                }
            }
        }
    }

    private static void AssertMethodExists(string methodName)
    {
        var methods = typeof(TriviumContext).GetMethods()
            .Where(method => method.IsPublic && string.Equals(method.Name, methodName, StringComparison.Ordinal))
            .ToArray();

        Assert.NotEmpty(methods);
    }

    private static string TrimCode(string cell)
    {
        return cell.Trim('`');
    }

    private static string ExtractAttribute(string cell)
    {
        var open = cell.IndexOf('[', StringComparison.Ordinal);
        var close = cell.IndexOf(']', StringComparison.Ordinal);

        Assert.True(open >= 0 && close > open);

        return cell[(open + 1)..close];
    }

    private static List<string[]> ReadTable(string heading)
    {
        var path = Path.Combine(RepositoryRootResolver.Resolve(), "docs", "reference", "telegram-coverage.md");
        var lines = File.ReadAllLines(path);
        var headingIndex = Array.IndexOf(lines, heading);

        Assert.True(headingIndex >= 0, $"The document has no '{heading}' heading.");

        var rows = new List<string[]>();
        var inTable = false;

        for (var index = headingIndex + 1; index < lines.Length; index++)
        {
            var line = lines[index];

            if (line.StartsWith("## ", StringComparison.Ordinal))
            {
                break;
            }

            if (!line.StartsWith('|'))
            {
                if (inTable)
                {
                    break;
                }

                continue;
            }

            inTable = true;

            var cells = line
                .Trim()
                .Trim('|')
                .Split('|')
                .Select(static cell => cell.Trim())
                .ToArray();

            if (cells.All(static cell => cell.Length > 0 && cell.All(static character => character is '-' or ':')))
            {
                continue;
            }

            rows.Add(cells);
        }

        Assert.NotEmpty(rows);
        rows.RemoveAt(0);

        return rows;
    }

    private sealed record FeatureRow(string Feature, string Support);
}
