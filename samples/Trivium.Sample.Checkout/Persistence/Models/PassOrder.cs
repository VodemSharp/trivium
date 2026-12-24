using System.Globalization;
using Trivium.Identifiers;
using Trivium.Sample.Checkout.Enums;
using Trivium.Sample.Checkout.ValueObjects;

namespace Trivium.Sample.Checkout.Persistence.Models;

/// <summary>Immutable conversation-state payload for one pass order.</summary>
internal sealed record PassOrder(
    int Number,
    ChatId ChatId,
    string TierId,
    string TierName,
    int PriceInStars,
    PassOrderStatus Status,
    int WidgetMessageId = 0,
    int InvoiceMessageId = 0,
    PassStartDate? StartDate = null,
    bool StartDateConfirmed = false,
    int WidgetRevision = 0,
    string? TelegramChargeId = null)
{
    internal string PaymentPayload =>
        string.Create(CultureInfo.InvariantCulture, $"pass:{Number}");
}
