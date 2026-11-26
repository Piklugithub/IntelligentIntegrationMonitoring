
using IntelligentMonitoring.AgentFramework.Learning.Executors;
using IntelligentMonitoring.AgentFramework.Learning.Models;
using Microsoft.Agents.AI.Workflows;
using System.Diagnostics;

// 1. Create executors.
var dispatcher = new InvestigationDispatcherExecutor();

var transactionEvidence = new TransactionEvidenceExecutor();

var serviceHealthEvidence = new ServiceHealthEvidenceExecutor();

var aggregator = new EvidenceAggregationExecutor();

// 2. Build the workflow.
WorkflowBuilder builder = new(dispatcher);

// 3. Fan-out: send context to both evidence executors.
builder.AddFanOutEdge(
    dispatcher,
    [transactionEvidence, serviceHealthEvidence]);

// 4. Fan-in: wait for both evidence executors.
builder.AddFanInBarrierEdge(
    [transactionEvidence, serviceHealthEvidence],
    aggregator);

// 5. Only expose the aggregator's output.
builder.WithOutputFrom(aggregator);

// 6. Build workflow.
var workflow = builder
    .WithName("ParallelInvestigationAggregationWorkflow")
    .WithDescription(
        "Retrieves independent evidence concurrently and aggregates the results.")
    .Build();

// 7. Prepare input.
var input = new InvestigationWorkflowContext
{
    EventId = Guid.NewGuid(),
    TransactionId = "TXN-20003",
    TraceId = "TRACE-20003",
    ServiceName = "warehouse-events-api",
    Environment = "QA"
};

Console.WriteLine("========================================");
Console.WriteLine("PARALLEL INVESTIGATION WITH AGGREGATION");
Console.WriteLine("========================================");

var stopwatch = Stopwatch.StartNew();

try
{
    await using var run = await InProcessExecution.RunAsync(
        workflow,
        input);

    foreach (var workflowEvent in run.NewEvents)
    {
        if (workflowEvent is ExecutorCompletedEvent completed)
        {
            Console.WriteLine(
                $"Executor completed: {completed.ExecutorId}");
        }

        if (workflowEvent is WorkflowOutputEvent output &&
            output.Data is EvidenceAggregationResult result &&
            result.IsComplete)
        {
            Console.WriteLine();
            Console.WriteLine("========== COMBINED EVIDENCE ==========");

            Console.WriteLine(
                $"Evidence collected: {result.EvidenceCount}");

            foreach (var evidence in result.Evidence)
            {
                Console.WriteLine();
                Console.WriteLine($"Source: {evidence.Source}");
                Console.WriteLine($"Transaction: {evidence.TransactionId}");
                Console.WriteLine($"Success: {evidence.IsSuccessful}");
                Console.WriteLine($"Details: {evidence.Details}");
                Console.WriteLine(
                    $"Duration: {evidence.ExecutionDurationMs} ms");
            }

            Console.WriteLine();
            Console.WriteLine("========== INVESTIGATION SUMMARY ==========");

            foreach (var evidence in result.Evidence)
            {
                Console.WriteLine(
                    $"{evidence.Source}: {evidence.Details}");
            }
        }
    }
}
catch (Exception ex)
{
    Console.WriteLine("Workflow execution failed.");
    Console.WriteLine($"Exception: {ex.GetType().Name}");
    Console.WriteLine(ex.Message);
}

stopwatch.Stop();

Console.WriteLine();
Console.WriteLine("========================================");
Console.WriteLine(
    $"Total workflow duration: {stopwatch.ElapsedMilliseconds} ms");
Console.WriteLine("WORKFLOW FINISHED");
Console.WriteLine("========================================");
