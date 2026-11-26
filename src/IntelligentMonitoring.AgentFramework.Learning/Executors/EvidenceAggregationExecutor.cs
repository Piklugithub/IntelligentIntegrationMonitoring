
using IntelligentMonitoring.AgentFramework.Learning.Models;
using Microsoft.Agents.AI.Workflows;

namespace IntelligentMonitoring.AgentFramework.Learning.Executors;

internal sealed class EvidenceAggregationExecutor()
    : Executor<EvidenceResult, EvidenceAggregationResult>(
        "EvidenceAggregationExecutor")
{
    private const int ExpectedEvidenceCount = 2;

    private readonly object _syncLock = new();

    private readonly List<EvidenceResult> _evidence = [];

    public override ValueTask<EvidenceAggregationResult> HandleAsync(
        EvidenceResult input,
        IWorkflowContext context,
        CancellationToken cancellationToken = default)
    {
        EvidenceAggregationResult result;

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

            result = new EvidenceAggregationResult
            {
                IsComplete = _evidence.Count == ExpectedEvidenceCount,
                EvidenceCount = _evidence.Count,
                ExpectedEvidenceCount = ExpectedEvidenceCount,
                Evidence = _evidence.ToList()
            };
        }

        Console.WriteLine(
            $"Evidence collected: {result.EvidenceCount}/{result.ExpectedEvidenceCount}");

        if (result.IsComplete)
        {
            Console.WriteLine("All evidence collected successfully.");
        }

        return ValueTask.FromResult(result);
    }
}
