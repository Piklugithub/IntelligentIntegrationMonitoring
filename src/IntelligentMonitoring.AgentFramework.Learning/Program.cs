
using IntelligentMonitoring.AgentFramework.Learning.Executors;
using IntelligentMonitoring.AgentFramework.Learning.Models;
using Microsoft.Agents.AI;
using Microsoft.Agents.AI.Workflows;
using Microsoft.Extensions.AI;
using OllamaSharp;
using System.Diagnostics;

// =====================================================
// 1. Create executors
// =====================================================

var dispatcher = new InvestigationDispatcherExecutor();

var transactionEvidence = new TransactionEvidenceExecutor();

var serviceHealthEvidence = new ServiceHealthEvidenceExecutor();

var aggregator = new EvidenceAggregationExecutor();

var promptExecutor = new EvidenceToPromptExecutor();

// =====================================================
// 2. Configure the Ollama AI Agent
// =====================================================

// Configure Ollama
var endpoint = "http://localhost:11434";
var modelName = "qwen2.5:3b";

var httpClient = new HttpClient
{
    BaseAddress = new Uri(endpoint),
    Timeout = TimeSpan.FromMinutes(5)
};

IChatClient chatClient = new OllamaApiClient(
    httpClient,
    modelName);

// Create AI Agent
AIAgent investigationAgent = chatClient.AsAIAgent(
    name: "IntegrationInvestigationAgent",
    instructions: """
        You are an enterprise supply chain integration
        failure investigation specialist.

        Analyse only the supplied evidence.

        Never invent transaction details or log entries.
        Distinguish confirmed facts from probable causes.
        Explain potential business impact.
        Recommend practical troubleshooting actions.
        Identify missing evidence when information is insufficient.

        Structure your response using:

        - Investigation Summary
        - Confirmed Facts
        - Probable Root Cause
        - Business Impact
        - Recommended Actions
        - Missing Information
        """);

var aiAnalysisExecutor = new AgentAnalysisExecutor(
    investigationAgent);
// =====================================================
// 3. Build the workflow
// =====================================================

WorkflowBuilder builder = new(dispatcher);

// Fan-out: retrieve evidence concurrently.
builder.AddFanOutEdge(
    dispatcher,
    [transactionEvidence, serviceHealthEvidence]);

// Fan-in: wait for both evidence sources.
builder.AddFanInBarrierEdge(
    [transactionEvidence, serviceHealthEvidence],
    aggregator);

// Convert aggregated evidence into an AI prompt.
builder.AddEdge(aggregator, promptExecutor);

// Send the prompt to the AI Agent.
builder.AddEdge(promptExecutor, aiAnalysisExecutor);

// Only expose the AI Agent's output.
builder.WithOutputFrom(aiAnalysisExecutor);

// =====================================================
// 4. Build workflow
// =====================================================

var workflow = builder
    .WithName("AiPoweredInvestigationWorkflow")
    .WithDescription(
        "Retrieves evidence in parallel, aggregates it, " +
        "and analyses it using an AI agent.")
    .Build();

// =====================================================
// 5. Prepare investigation input
// =====================================================

var input = new InvestigationWorkflowContext
{
    EventId = Guid.NewGuid(),
    TransactionId = "TXN-20003",
    TraceId = "TRACE-20003",
    ServiceName = "warehouse-events-api",
    Environment = "QA"
};

Console.WriteLine("========================================");
Console.WriteLine("AI-POWERED INTEGRATION INVESTIGATION");
Console.WriteLine("========================================");

var stopwatch = Stopwatch.StartNew();

// =====================================================
// 6. Execute workflow
// =====================================================


try
{
    await using var run = await InProcessExecution.RunAsync(
        workflow,
        input);

    Console.WriteLine();
    Console.WriteLine("========== WORKFLOW EVENTS ==========");

    foreach (var workflowEvent in run.NewEvents)
    {
        if (workflowEvent is ExecutorCompletedEvent completed)
        {
            Console.WriteLine(
                $"Executor completed: {completed.ExecutorId}");
        }

        if (workflowEvent is WorkflowOutputEvent output &&
            output.Data is string aiResponse)
        {
            Console.WriteLine();
            Console.WriteLine("========== AI INVESTIGATION RESULT ==========");
            Console.WriteLine(aiResponse);
        }

        if (workflowEvent is WorkflowErrorEvent error)
        {
            Console.WriteLine();
            Console.WriteLine("Workflow error:");
            Console.WriteLine(error.Data);
        }
    }

    Console.WriteLine();
    Console.WriteLine(
     $"Total outgoing events: {run.OutgoingEvents.Count()}");
}
catch (Exception ex)
{
    Console.WriteLine();
    Console.WriteLine("Workflow execution failed.");
    Console.WriteLine($"Exception: {ex.GetType().Name}");
    Console.WriteLine($"Message: {ex.Message}");
}


stopwatch.Stop();

// =====================================================
// 7. Execution summary
// =====================================================

Console.WriteLine();
Console.WriteLine("========================================");
Console.WriteLine(
    $"Total workflow duration: {stopwatch.ElapsedMilliseconds} ms");
Console.WriteLine("WORKFLOW FINISHED");
Console.WriteLine("========================================");
