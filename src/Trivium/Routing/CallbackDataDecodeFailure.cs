namespace Trivium.Routing;

/// <summary>Why decoding a callback payload failed.</summary>
public enum CallbackDataDecodeFailure
{
    /// <summary>The payload is malformed or does not match the codec's schema.</summary>
    Malformed = 0,

    /// <summary>The payload declares a version the codec does not understand.</summary>
    UnsupportedVersion,

    /// <summary>The decode succeeded.</summary>
    None
}
