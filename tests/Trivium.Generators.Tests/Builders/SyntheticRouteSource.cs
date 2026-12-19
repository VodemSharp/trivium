using System.Globalization;
using System.Text;

namespace Trivium.Generators.Tests.Builders;

/// <summary>Builds a synthetic controller with a configurable number of command routes.</summary>
internal static class SyntheticRouteSource
{
    internal static string CreateCommands(int count)
    {
        var builder = new StringBuilder();

        builder.AppendLine("[BotController]");
        builder.AppendLine("internal static class SampleController");
        builder.AppendLine("{");

        for (var index = 0; index < count; index++)
        {
            var number = index.ToString(CultureInfo.InvariantCulture);
            var attribute = $"    [MessageCommand(\"/command{number}\")]";
            var description = $"    [CommandDescription(\"Command {number}\")]";

            builder.AppendLine(attribute);
            builder.AppendLine(description);
            builder.AppendLine(CultureInfo.InvariantCulture, $"    public static Task Command{number}()");
            builder.AppendLine("    {");
            builder.AppendLine("        return Task.CompletedTask;");
            builder.AppendLine("    }");
            builder.AppendLine();
        }

        builder.AppendLine("}");

        return builder.ToString();
    }
}
