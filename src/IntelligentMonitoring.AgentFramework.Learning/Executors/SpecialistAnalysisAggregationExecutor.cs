
using IntelligentMonitoring.AgentFramework.Learning.Models;
using Microsoft.Agents.AI.Workflows;

namespace IntelligentMonitoring.AgentFramework.Learning.Executors;

[SendsMessage(typeof(SpecialistAnalysisAggregationResult))]
public sealed partial class SpecialistAnalysisAggregationExecutor
    : Executor<string>
{
    private const int ExpectedResultCount = 2;

    private readonly List<string> _analyses = [];
    private readonly object _lock = new();

    public SpecialistAnalysisAggregationExecutor()
        : base("SpecialistAnalysisAggregationExecutor")
    {
    }

    public override async ValueTask HandleAsync(
        string input,
        IWorkflowContext context,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        SpecialistAnalysisAggregationResult? completedResult = null;

        lock (_lock)
        {
            _analyses.Add(input);

            Console.WriteLine(
                $"Specialist response received: {_analyses.Count}/{ExpectedResultCount}");

            if (_analyses.Count == ExpectedResultCount)
            {
                completedResult = new SpecialistAnalysisAggregationResult
                {
                    IsComplete = true,
                    ExpectedResultCount = ExpectedResultCount,
                    Analyses = [.. _analyses]
                };
            }
        }

        // Send the aggregated result only after both agents finish.
        if (completedResult is not null)
        {
            await context.SendMessageAsync(
                completedResult,
                cancellationToken);

            Console.WriteLine(
                "Both specialist analyses received. Sending results to coordinator.");
        }
    }
}
