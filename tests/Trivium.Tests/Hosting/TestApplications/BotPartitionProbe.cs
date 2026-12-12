using Trivium.Bots;

namespace Trivium.Tests.Hosting.TestApplications;

/// <summary>A scoped service that reads the bot handling the current update.</summary>
internal sealed class BotPartitionProbe(IBotContextAccessor accessor)
{
    internal BotInfo? BotInfo => accessor.BotInfo;
}
