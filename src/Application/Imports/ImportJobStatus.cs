using System.Text.Json.Serialization;

namespace InvestAdvisor.Application.Imports;

[JsonConverter(typeof(JsonStringEnumConverter))]
public enum ImportJobStatus
{
    Queued,
    Parsing,
    AwaitingConfirmation,
    Confirmed,
    Committing,
    Completed,
    Cancelled,
    Failed,
    Expired
}
