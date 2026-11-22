
using IntelligentMonitoring.AgentFramework.Learning.Models;
using Microsoft.Agents.AI.Workflows;

namespace IntelligentMonitoring.AgentFramework.Learning.Executors;

internal sealed class ValidationFailureExecutor()
    : Executor<InvestigationValidationResult, InvestigationPreparationResult>(
        "ValidationFailureExecutor")
{
    public override ValueTask<InvestigationPreparationResult> HandleAsync(
        InvestigationValidationResult input,
        IWorkflowContext context,
        CancellationToken cancellationToken = default)
    {
        Console.WriteLine();
        Console.WriteLine("[ValidationFailureExecutor]");
        Console.WriteLine("Investigation cannot continue.");

        var result = new InvestigationPreparationResult
        {
            EventId = input.Context?.EventId ?? Guid.Empty,
            TransactionId = input.Context?.TransactionId ?? string.Empty,
            TraceId = input.Context?.TraceId ?? string.Empty,
            ServiceName = input.Context?.ServiceName ?? string.Empty,
            Environment = input.Context?.Environment ?? string.Empty,
            Status = "ValidationFailed",
            Message = input.ErrorMessage ?? "Unknown validation error."
        };

        Console.WriteLine($"Reason: {result.Message}");

        return ValueTask.FromResult(result);
    }
}
