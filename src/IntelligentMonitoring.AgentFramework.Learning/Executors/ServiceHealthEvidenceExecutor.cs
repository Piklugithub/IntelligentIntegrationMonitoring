
using System.Diagnostics;
using IntelligentMonitoring.AgentFramework.Learning.Models;
using Microsoft.Agents.AI.Workflows;

namespace IntelligentMonitoring.AgentFramework.Learning.Executors;

internal sealed class ServiceHealthEvidenceExecutor()
    : Executor<InvestigationWorkflowContext, EvidenceResult>(
        "ServiceHealthEvidenceExecutor")
{
    public override async ValueTask<EvidenceResult> HandleAsync(
        InvestigationWorkflowContext input,
        IWorkflowContext context,
        CancellationToken cancellationToken = default)
    {
        var stopwatch = Stopwatch.StartNew();

        Console.WriteLine();
        Console.WriteLine("[ServiceHealthEvidenceExecutor]");
        Console.WriteLine(
            $"Checking service health: {input.ServiceName}");

        // Simulate service health API retrieval.
        await Task.Delay(
            TimeSpan.FromSeconds(3),
            cancellationToken);

        stopwatch.Stop();

        Console.WriteLine("Service health information retrieved.");

        return new EvidenceResult
        {
            Source = "Service Health API",
            TransactionId = input.TransactionId,
            IsSuccessful = true,
            Details = "Service is reachable. Health status: Degraded.",
            ExecutionDurationMs = stopwatch.ElapsedMilliseconds
        };
    }
}
