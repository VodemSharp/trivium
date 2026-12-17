namespace Trivium.Generators.Emission;

/// <summary>
/// Emits the application composition root <c>AddTrivium</c> consumes through <c>ITriviumApplication</c>. It only
/// delegates to the other generated artifacts, so the host never scans or reflects over the consumer assembly.
/// </summary>
internal static class ApplicationEmitter
{
    internal const string HintName = "TriviumApplication.g.cs";

    internal static string Emit()
    {
        var file = new GeneratedFile();

        file.AppendLine("/// <summary>The generated application composition used by AddTrivium.</summary>");
        file.AppendGeneratedCodeAttribute();
        file.AppendLine("internal sealed class TriviumApplication : global::Trivium.Hosting.ITriviumApplication");
        file.AppendLine("{");
        file.AppendLine("    public static global::Trivium.Routing.TriviumRouteTable CreateRouteTable()");
        file.AppendLine("    {");
        file.AppendLine("        return global::Trivium.Generated.TriviumRouteTableProvider.Create();");
        file.AppendLine("    }");
        file.AppendLine();
        file.AppendLine("    public static global::Trivium.Dispatch.IHandlerInvoker CreateHandlerInvoker()");
        file.AppendLine("    {");
        file.AppendLine("        return new global::Trivium.Generated.TriviumHandlerInvoker();");
        file.AppendLine("    }");
        file.AppendLine();
        file.AppendLine(
            "    public static void RegisterServices(global::Microsoft.Extensions.DependencyInjection.IServiceCollection services)");
        file.AppendLine("    {");
        file.AppendLine("        global::Trivium.Generated.TriviumServiceMap.Register(services);");
        file.AppendLine("    }");
        file.AppendLine();
        file.AppendLine(
            "    public static global::System.Collections.Generic.IReadOnlyList<global::Trivium.Routing.CommandManifestEntry> GetCommandManifest(string botName)");
        file.AppendLine("    {");
        file.AppendLine("        return global::Trivium.Generated.TriviumCommandManifest.Create(botName);");
        file.AppendLine("    }");
        file.AppendLine();
        file.AppendLine(
            "    public static global::System.Collections.Generic.IReadOnlyList<global::Telegram.Bot.Types.BotCommand> GetCommands(string botName)");
        file.AppendLine("    {");
        file.AppendLine("        return global::Trivium.Generated.TriviumCommandManifest.CreateCommands(botName);");
        file.AppendLine("    }");
        file.AppendLine();
        file.AppendLine(
            "    public static global::System.Collections.Generic.IReadOnlyList<global::Telegram.Bot.Types.Enums.UpdateType> GetAllowedUpdates(string botName)");
        file.AppendLine("    {");
        file.AppendLine("        return global::Trivium.Generated.TriviumAllowedUpdateSet.Create(botName);");
        file.AppendLine("    }");
        file.AppendLine("}");

        return file.Build();
    }
}
