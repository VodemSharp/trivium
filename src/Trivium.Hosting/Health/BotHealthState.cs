namespace Trivium.Hosting.Health;

/// <summary>The observed health of one bot's transport.</summary>
internal readonly record struct BotHealthState(
    bool IsRunning,
    DateTimeOffset? LastSuccessAt,
    DateTimeOffset? LastFailureAt,
    int ConsecutiveFailures,
    string? LastError);
