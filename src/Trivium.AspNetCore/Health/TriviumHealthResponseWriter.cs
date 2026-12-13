using System.Buffers;
using System.Globalization;
using System.Text.Json;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace Trivium.AspNetCore.Health;

/// <summary>Writes a health report as JSON, including the per-check data.</summary>
internal static class TriviumHealthResponseWriter
{
    internal static async Task WriteAsync(HttpContext context, HealthReport report)
    {
        ArgumentNullException.ThrowIfNull(context);
        ArgumentNullException.ThrowIfNull(report);

        var buffer = new ArrayBufferWriter<byte>();

        await using (var writer = new Utf8JsonWriter(buffer))
        {
            writer.WriteStartObject();
            writer.WriteString("status", report.Status.ToString());
            writer.WriteString("totalDuration", Format(report.TotalDuration));
            writer.WriteStartObject("checks");

            foreach (var (name, entry) in report.Entries)
            {
                writer.WriteStartObject(name);
                writer.WriteString("status", entry.Status.ToString());
                writer.WriteString("description", entry.Description ?? string.Empty);
                writer.WriteString("duration", Format(entry.Duration));
                writer.WriteStartObject("data");

                foreach (var (key, value) in entry.Data)
                {
                    WriteValue(writer, key, value);
                }

                writer.WriteEndObject();
                writer.WriteEndObject();
            }

            writer.WriteEndObject();
            writer.WriteEndObject();
        }

        context.Response.ContentType = "application/json; charset=utf-8";

        await context.Response.Body.WriteAsync(buffer.WrittenMemory, context.RequestAborted);
    }

    private static string Format(TimeSpan value)
    {
        return value.ToString("c", CultureInfo.InvariantCulture);
    }

    private static void WriteValue(Utf8JsonWriter writer, string propertyName, object? value)
    {
        switch (value)
        {
            case null:
            {
                writer.WriteNull(propertyName);
                break;
            }

            case string text:
            {
                writer.WriteString(propertyName, text);
                break;
            }

            case bool flag:
            {
                writer.WriteBoolean(propertyName, flag);
                break;
            }

            case int number:
            {
                writer.WriteNumber(propertyName, number);
                break;
            }

            case long number:
            {
                writer.WriteNumber(propertyName, number);
                break;
            }

            case double number:
            {
                writer.WriteNumber(propertyName, number);
                break;
            }

            case decimal number:
            {
                writer.WriteNumber(propertyName, number);
                break;
            }

            case DateTimeOffset timestamp:
            {
                writer.WriteString(propertyName, timestamp.ToString("O", CultureInfo.InvariantCulture));
                break;
            }

            case DateTime timestamp:
            {
                writer.WriteString(propertyName, timestamp.ToString("O", CultureInfo.InvariantCulture));
                break;
            }

            case TimeSpan duration:
            {
                writer.WriteString(propertyName, Format(duration));
                break;
            }

            case IReadOnlyDictionary<string, object> dictionary:
            {
                WriteDictionary(writer, propertyName, dictionary);
                break;
            }

            case IDictionary<string, object> dictionary:
            {
                WriteDictionary(writer, propertyName, dictionary);
                break;
            }

            default:
            {
                writer.WriteString(propertyName, value.ToString() ?? string.Empty);
                break;
            }
        }
    }

    private static void WriteDictionary(
        Utf8JsonWriter writer,
        string propertyName,
        IEnumerable<KeyValuePair<string, object>> values)
    {
        writer.WriteStartObject(propertyName);

        foreach (var (key, value) in values)
        {
            WriteValue(writer, key, value);
        }

        writer.WriteEndObject();
    }
}
