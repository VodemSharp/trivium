using Trivium.Updates;

namespace Trivium.Dispatch;

/// <summary>The text an update offers to the matcher, with the caption a route can match instead.</summary>
internal readonly record struct UpdateText(string? Text, string? Caption)
{
    internal static UpdateText From(UpdateEnvelope envelope)
    {
        if (!envelope.Kind.IsMessageKind())
        {
            return envelope.Kind switch
            {
                UpdateKind.CallbackQuery => new UpdateText(envelope.Update.CallbackQuery?.Data, null),
                UpdateKind.InlineQuery => new UpdateText(envelope.Update.InlineQuery?.Query, null),
                _ => default
            };
        }

        var message = UpdateResolver.FindMessage(envelope.Update, envelope.Kind);

        return new UpdateText(message?.Text, message?.Caption);
    }
}
