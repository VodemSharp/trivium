using System.Collections.Immutable;
using Trivium.Generators.Handlers;

namespace Trivium.Generators.Emission;

/// <summary>
/// Emits the DI registrations for the controllers the generator validated. A controller is registered once, with the
/// lifetime its <c>[ControllerLifetime]</c> attribute declares; the host owns the call to <c>Register</c>.
/// </summary>
internal static class ServiceMapEmitter
{
    internal const string HintName = "TriviumServiceMap.g.cs";

    internal static string Emit(ImmutableArray<ControllerDeclaration> controllers)
    {
        var ordered = controllers
            .OrderBy(static controller => controller.TypeName, StringComparer.Ordinal)
            .ToArray();

        var file = new GeneratedFile();

        file.AppendLine("/// <summary>The DI registrations generated from the attribute-first handlers.</summary>");
        file.AppendGeneratedCodeAttribute();
        file.AppendLine("internal static class TriviumServiceMap");
        file.AppendLine("{");
        file.AppendLine(
            "    internal static void Register(global::Microsoft.Extensions.DependencyInjection.IServiceCollection services)");
        file.AppendLine("    {");
        file.AppendLine("        global::System.ArgumentNullException.ThrowIfNull(services);");

        foreach (var controller in ordered)
        {
            file.Append("        global::Microsoft.Extensions.DependencyInjection.ServiceCollectionServiceExtensions.");
            file.Append(GetRegistrationMethod(controller.Lifetime ?? ServiceLifetime.Scoped));
            file.Append("<global::");
            file.Append(controller.TypeName);
            file.AppendLine(">(services);");
        }

        file.AppendLine("    }");
        file.AppendLine("}");

        return file.Build();
    }

    private static string GetRegistrationMethod(ServiceLifetime lifetime)
    {
        return lifetime switch
        {
            ServiceLifetime.Transient => "AddTransient",
            ServiceLifetime.Singleton => "AddSingleton",
            _ => "AddScoped"
        };
    }
}
