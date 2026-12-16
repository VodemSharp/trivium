using System.Text.Json.Serialization;

namespace Trivium.Sample.Postgres.Models;

/// <summary>The lifecycle status recorded on a sample flow.</summary>
[JsonConverter(typeof(JsonStringEnumConverter<FlowStatus>))]
public enum FlowStatus
{
    /// <summary>The flow was started.</summary>
    Started,

    /// <summary>The flow advanced to its next step.</summary>
    Continued,

    /// <summary>The flow was initialized from the profile command.</summary>
    Profile,

    /// <summary>The flow was cancelled.</summary>
    Cancelled
}
