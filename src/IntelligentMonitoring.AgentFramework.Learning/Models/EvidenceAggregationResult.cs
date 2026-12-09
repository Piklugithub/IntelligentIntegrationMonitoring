
namespace IntelligentMonitoring.AgentFramework.Learning.Models;

public sealed record EvidenceAggregationResult
{
    public bool IsComplete { get; init; }

    public int EvidenceCount { get; init; }

    public int ExpectedEvidenceCount { get; init; }

    public List<EvidenceResult> Evidence { get; init; } = [];
}
