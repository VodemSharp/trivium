using Trivium.Routing.Attributes;

namespace Trivium.Generators.Smoke;

[BotController]
internal static class SampleController
{
    [MessageCommand("/start")]
    [CommandDescription("Start the smoke bot.")]
    public static Task StartAsync()
    {
        return Task.CompletedTask;
    }
}
