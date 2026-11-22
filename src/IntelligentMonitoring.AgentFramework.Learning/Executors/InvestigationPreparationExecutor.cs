
using IntelligentMonitoring.AgentFramework.Learning.Models;
using Microsoft.Agents.AI.Workflows;

namespace IntelligentMonitoring.AgentFramework.Learning.Executors;

internal sealed class InvestigationPreparationExecutor()
    : Executor<InvestigationValidationResult, InvestigationPreparationResult>(
        "InvestigationPreparationExecutor")
{
    public override ValueTask<InvestigationPreparationResult> HandleAsync(
        InvestigationValidationResult input,
        IWorkflowContext context,
        CancellationToken cancellationToken = default)
    {
        var investigation = input.Context
            ?? throw new InvalidOperationException(
                "Validated investigation context is missing.");

        Console.WriteLine();
        Console.WriteLine("[InvestigationPreparationExecutor]");
        Console.WriteLine(
            $"Preparing investigation for {investigation.TransactionId}");

        var result = new InvestigationPreparationResult
        {
            EventId = investigation.EventId,
            TransactionId = investigation.TransactionId,
            TraceId = investigation.TraceId,
            ServiceName = investigation.ServiceName,
            Environment = investigation.Environment,
            Status = "Prepared",
            Message =
                $"Investigation prepared for {investigation.TransactionId}"
        };

        Console.WriteLine("Preparation completed.");

        return ValueTask.FromResult(result);
    }
}
