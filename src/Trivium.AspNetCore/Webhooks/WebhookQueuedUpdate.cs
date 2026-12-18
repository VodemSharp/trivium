using System.Diagnostics;
using Telegram.Bot.Types;
using Trivium.Identifiers;

namespace Trivium.AspNetCore.Webhooks;

/// <summary>One update waiting for the background webhook dispatcher.</summary>
internal readonly record struct WebhookQueuedUpdate(
    BotId BotId,
    Update Update,
    ActivityContext ParentContext);
