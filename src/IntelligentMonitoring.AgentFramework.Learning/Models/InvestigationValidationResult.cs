
namespace IntelligentMonitoring.AgentFramework.Learning.Models;

public sealed record InvestigationValidationResult
{
    public bool IsValid { get; init; }

    public InvestigationWorkflowContext? Context { get; init; }

    public string? ErrorMessage { get; init; }
}
