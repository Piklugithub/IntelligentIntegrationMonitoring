
namespace IntelligentMonitoring.AgentFramework.Learning.Models;

public sealed record EvidenceResult
{
    public string Source { get; init; } = string.Empty;

    public string TransactionId { get; init; } = string.Empty;

    public bool IsSuccessful { get; init; }

    public string Details { get; init; } = string.Empty;

    public long ExecutionDurationMs { get; init; }
}
