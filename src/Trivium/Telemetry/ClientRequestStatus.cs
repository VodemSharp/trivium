using System.Globalization;

namespace Trivium.Telemetry;

/// <summary>The outcome recorded for one outbound Telegram Bot API request.</summary>
public sealed class ClientRequestStatus
{
    private ClientRequestStatus(string value, bool isError)
    {
        Value = value;
        IsError = isError;
    }

    /// <summary>Gets the successful request status.</summary>
    public static ClientRequestStatus Ok { get; } = new("ok", isError: false);

    /// <summary>Gets the cancelled request status.</summary>
    public static ClientRequestStatus Cancelled { get; } = new("cancelled", isError: false);

    /// <summary>Gets the non-API failure status.</summary>
    public static ClientRequestStatus Error { get; } = new("error", isError: true);

    /// <summary>Gets the telemetry value for the status.</summary>
    public string Value { get; }

    /// <summary>Gets whether the status represents a failed request.</summary>
    public bool IsError { get; }

    /// <summary>Creates a status for a Telegram Bot API error code.</summary>
    /// <param name="errorCode">The positive Telegram API error code.</param>
    /// <returns>The error code status.</returns>
    /// <exception cref="ArgumentOutOfRangeException">Thrown when <paramref name="errorCode"/> is not positive.</exception>
    public static ClientRequestStatus FromApiError(int errorCode)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(errorCode);

        return new ClientRequestStatus(
            errorCode.ToString(CultureInfo.InvariantCulture),
            isError: true);
    }

    /// <inheritdoc />
    public override string ToString()
    {
        return Value;
    }
}
