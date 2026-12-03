
namespace IntelligentMonitoring.AgentFramework.Learning.Models;

public sealed record SpecialistAnalysisAggregationResult
{
    public bool IsComplete { get; init; }

    public int ExpectedResultCount { get; init; }

    public List<string> Analyses { get; init; } = [];
}
