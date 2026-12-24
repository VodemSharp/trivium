namespace Trivium.Sample.Checkout.Enums;

/// <summary>The stage of an in-memory pass order.</summary>
internal enum PassOrderStatus
{
    /// <summary>The start-date calendar widget has been sent and is waiting for a confirmed date.</summary>
    ChoosingStartDate,

    /// <summary>The Stars invoice has been sent and is waiting for Telegram payment updates.</summary>
    InvoiceSent,

    /// <summary>The Stars payment completed.</summary>
    Paid,

    /// <summary>The Stars payment failed validation and was refunded.</summary>
    Refunded
}
