
using System.Diagnostics;
using IntelligentMonitoring.AgentFramework.Learning.Models;
using Microsoft.Agents.AI.Workflows;

namespace IntelligentMonitoring.AgentFramework.Learning.Executors;

internal sealed class TransactionEvidenceExecutor()
    : Executor<InvestigationWorkflowContext, EvidenceResult>(
        "TransactionEvidenceExecutor")
{
    public override async ValueTask<EvidenceResult> HandleAsync(
        InvestigationWorkflowContext input,
        IWorkflowContext context,
        CancellationToken cancellationToken = default)
    {
        var stopwatch = Stopwatch.StartNew();

        Console.WriteLine();
        Console.WriteLine("[TransactionEvidenceExecutor]");
        Console.WriteLine(
            $"Retrieving transaction evidence: {input.TransactionId}");

        // Simulate SQL Server retrieval.
        await Task.Delay(
            TimeSpan.FromSeconds(2),
            cancellationToken);

        stopwatch.Stop();

        Console.WriteLine("Transaction evidence retrieved.");

        return new EvidenceResult
        {
            Source = "SQL Server",
            TransactionId = input.TransactionId,
            IsSuccessful = true,
            Details = "Transaction failed with DOWNSTREAM_TIMEOUT.",
            ExecutionDurationMs = stopwatch.ElapsedMilliseconds
        };
    }
}
