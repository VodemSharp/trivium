using Trivium.Sample.Postgres.Enums;

namespace Trivium.Sample.Postgres.Persistence.Models;

/// <summary>The sample flow payload stored as JSONB.</summary>
/// <param name="Step">The current step of the flow.</param>
/// <param name="Status">The last transition recorded for the flow.</param>
public sealed record FlowState(int Step, FlowStatus Status);
