using Trivium.Routing.Attributes;

namespace Trivium.Generators.Smoke;

[BotController]
internal static class Handlers
{
    [MessageCommand("/start", Description = "Start the smoke bot.")]
    public static Task StartAsync()
    {
        return Task.CompletedTask;
    }
}
