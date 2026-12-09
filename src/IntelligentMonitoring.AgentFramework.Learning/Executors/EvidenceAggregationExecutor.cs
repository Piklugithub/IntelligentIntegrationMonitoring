
using IntelligentMonitoring.AgentFramework.Learning.Models;
using Microsoft.Agents.AI.Workflows;

namespace IntelligentMonitoring.AgentFramework.Learning.Executors;

[SendsMessage(typeof(EvidenceAggregationResult))]
internal sealed class EvidenceAggregationExecutor()
    : Executor<EvidenceResult>("EvidenceAggregationExecutor")
{
    private const int ExpectedEvidenceCount = 2;

    private readonly object _syncLock = new();

    private readonly List<EvidenceResult> _evidence = [];

    public override async ValueTask HandleAsync(
        EvidenceResult input,
        IWorkflowContext context,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        EvidenceAggregationResult? completedResult = null;

        lock (_syncLock)
        {
            // Prevent duplicate evidence from the same source.
            if (_evidence.Any(x => x.Source == input.Source))
            {
                throw new InvalidOperationException(
                    $"Duplicate evidence received from {input.Source}.");
            }

            _evidence.Add(input);

            Console.WriteLine();
            Console.WriteLine("[EvidenceAggregationExecutor]");
            Console.WriteLine($"Received evidence from: {input.Source}");

            Console.WriteLine(
                $"Evidence collected: {_evidence.Count}/{ExpectedEvidenceCount}");

            // Create the final result only when all evidence arrives.
            if (_evidence.Count == ExpectedEvidenceCount)
            {
                completedResult = new EvidenceAggregationResult
                {
                    IsComplete = true,
                    EvidenceCount = _evidence.Count,
                    ExpectedEvidenceCount = ExpectedEvidenceCount,
                    Evidence = _evidence.ToList()
                };

                Console.WriteLine(
                    "All evidence collected successfully.");
            }
        }

        // Send downstream only once, after collecting all evidence.
        if (completedResult is not null)
        {
            await context.SendMessageAsync(completedResult);
        }
    }
}
