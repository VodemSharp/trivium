using System.Globalization;
using System.Text;
using Trivium.Sample.Checkout.ValueObjects;

namespace Trivium.Sample.Checkout.Widgets;

/// <summary>
/// Embedded HTML widget source and state encoding for the start-date calendar. The markup stays under the Bot API limits:
/// at most 32 KB of UTF-8 HTML and 4 KB after zlib compression.
/// </summary>
internal static class PassStartDateWidget
{
    private static string HtmlTemplate { get; } = LoadTemplate();

    internal static string Render()
    {
        return HtmlTemplate;
    }

    internal static string SerializeState(
        PassStartDate min,
        PassStartDate max,
        PassStartDate? selected,
        bool confirmed,
        int revision)
    {
        var selectedJson = selected is { } date
            ? string.Concat("\"", date.ToIso(), "\"")
            : "null";

        var confirmedJson = confirmed ? "true" : "false";

        return string.Create(
            CultureInfo.InvariantCulture,
            $$"""
            {
              "min": "{{min.ToIso()}}",
              "max": "{{max.ToIso()}}",
              "selected": {{selectedJson}},
              "confirmed": {{confirmedJson}},
              "revision": {{revision}}
            }
            """);
    }

    internal static string SerializeError(string message)
    {
        return $$"""
            {
              "error": "{{message}}"
            }
            """;
    }

    private static string LoadTemplate()
    {
        const string resourceName = "Trivium.Sample.Checkout.Widgets.PassStartDateWidget.html";

        var assembly = typeof(PassStartDateWidget).Assembly;

        using var manifestStream = assembly.GetManifestResourceStream(resourceName)
            ?? throw new InvalidOperationException($"Embedded widget '{resourceName}' was not found.");

        using var templateReader = new StreamReader(manifestStream, Encoding.UTF8);

        return templateReader.ReadToEnd();
    }
}
