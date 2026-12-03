namespace IntelligentMonitoring.AgentFramework.Learning.Models;

public sealed class InvestigationAnalysisResult
{
    public string InvestigationSummary { get; set; } = string.Empty;

    public List<string> ConfirmedFacts { get; set; } = [];

    public string ProbableRootCause { get; set; } = string.Empty;

    public string BusinessImpact { get; set; } = string.Empty;

    public List<string> RecommendedActions { get; set; } = [];

    public List<string> MissingInformation { get; set; } = [];

    public string ImpactLevel { get; set; } = "Unknown";
}