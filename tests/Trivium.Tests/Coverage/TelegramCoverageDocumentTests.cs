using System.Text.RegularExpressions;
using Telegram.Bot.Types.Enums;
using Trivium.Routing.Attributes;
using Trivium.Tests.Infrastructure;
using Trivium.WebApps;

namespace Trivium.Tests.Coverage;

public sealed class TelegramCoverageDocumentTests
{
    private static readonly Regex _backtickToken = new("`([^`]+)`", RegexOptions.Compiled);

    private static readonly FeatureRow[] _expectedFeatures =
    [
        new("Business connections", "Routed, Typed, Passthrough", "M7"),
        new("Business messages", "Routed, Typed, Sample", "M7"),
        new("Business profile", "Passthrough, Sample", "M7"),
        new("Business gifts/stars", "Passthrough, Sample", "M7"),
        new("Business stories", "Passthrough, Sample", "M7"),
        new("Business checklists", "Passthrough, Sample", "M7"),
        new("Telegram Stars", "Passthrough, Helper (refund)", "M7"),
        new("Gifts", "Passthrough, Sample", "M7"),
        new("Unique gifts", "Passthrough, Sample", "M7"),
        new("Gift presentation", "Passthrough", "M7"),
        new("Stories", "Routed where applicable, Passthrough", "M7"),
        new("Checklists", "Typed where applicable, Passthrough", "M7"),
        new("Rich messages", "Helper (`SendHtml`/`EditHtml`), Passthrough", "M7"),
        new("Rich message buttons", "Passthrough", "M7"),
        new("Ephemeral messages", "Typed, Passthrough, Helper (reply)", "M7"),
        new("Guest mode", "Routed, Typed, Helper (answer), Sample", "M7"),
        new("Managed bots", "Routed, Typed, Passthrough", "M7"),
        new("Communities", "Typed service messages, Passthrough", "M7"),
        new("Suggested posts", "Typed service messages, Passthrough, Helper", "M7"),
        new("Direct messages in channels", "Typed, Passthrough", "M7"),
        new("Live photos", "Passthrough, Helper (send)", "M7"),
        new("Poll media", "Typed, Passthrough", "M7"),
        new("Polls 9.6/10.x", "Typed, Passthrough", "M7"),
        new("Reactions", "Routed, Typed, Helper", "M7"),
        new("Boosts", "Routed, Typed, Passthrough", "M7"),
        new("Paid media", "Routed, Typed, Passthrough", "M7"),
        new("Verification", "Passthrough, Helper", "M7"),
        new("Profile photos", "Passthrough", "M7"),
        new("Profile audios", "Passthrough", "M7"),
        new("First profile audio", "Passthrough", "M7"),
        new("Video qualities", "Passthrough", "M7"),
        new("Private-chat topics", "Typed, Passthrough", "M7"),
        new("Topic permissions", "Passthrough", "M7"),
        new("User rating", "Passthrough", "M7"),
        new("Personal chat messages", "Passthrough", "M7"),
        new("Emoji status", "Passthrough", "M7"),
        new("Member tags", "Passthrough, Typed", "M7"),
        new("Owner changes", "Typed, Passthrough", "M7"),
        new("Paid message price changes", "Typed, Passthrough", "M7"),
        new("Direct message price changes", "Typed, Passthrough", "M7"),
        new("Message drafts", "Routed, Typed, Passthrough", "M7"),
        new("Chat join request queries", "Routed (`ChatJoinRequest`), Helper, Passthrough", "M7"),
        new("Mini Apps", "Helper (validation), Passthrough", "M7"),
        new("Webhook management", "Helper (hosting), Typed options", "M3/M4"),
        new("Command manifest", "Helper (sync; localized per language/scope)", "M3/M7"),
        new("Custom emoji in buttons", "Passthrough", "M7"),
        new("Disabled buttons", "Passthrough", "M7"),
        new("Force reply in inline keyboards", "Passthrough", "M7"),
        new("Date/time entities", "Passthrough", "M7"),
        new("Poll option add/delete", "Typed, Passthrough", "M7"),
        new("Paid broadcasts", "Documentation only", "M8"),
        new("Bot-to-bot communication", "Documentation only", "M7"),
        new("Mini App device/secure storage", "N/A", "—")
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
                Assert.Equal(4, row.Length);

                return new FeatureRow(row[0], row[2], row[3]);
            })
            .ToArray();

        // Assert
        Assert.Equal(_expectedFeatures, actual);

        foreach (var row in actual)
        {
            Assert.DoesNotContain("Not started", row.Support, StringComparison.OrdinalIgnoreCase);
            Assert.NotEmpty(row.Feature);
            Assert.NotEmpty(row.Milestone);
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

    private sealed record FeatureRow(string Feature, string Support, string Milestone);
}
