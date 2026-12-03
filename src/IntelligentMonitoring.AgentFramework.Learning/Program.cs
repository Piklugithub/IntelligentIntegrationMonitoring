
using IntelligentMonitoring.AgentFramework.Learning.Agents;
using IntelligentMonitoring.AgentFramework.Learning.Executors;
using IntelligentMonitoring.AgentFramework.Learning.Models;
using Microsoft.Extensions.AI;
using Microsoft.Agents.AI.Workflows;
using OllamaSharp;
using System.Diagnostics;

// =====================================================
// 1. Configure Ollama
// =====================================================

var ollamaEndpoint = "http://localhost:11434";
var ollamaModelName = "qwen2.5:3b";

var httpClient = new HttpClient
{
    BaseAddress = new Uri(ollamaEndpoint),
    Timeout = TimeSpan.FromMinutes(5)
};

IChatClient chatClient = new OllamaApiClient(
    httpClient,
    ollamaModelName);

// =====================================================
// 2. Create three specialized agents
// =====================================================

var agentFactory = new InvestigationAgentFactory(chatClient);

var transactionAgent =
    agentFactory.CreateTransactionAnalysisAgent();

var serviceHealthAgent =
    agentFactory.CreateServiceHealthAgent();

var coordinatorAgent =
    agentFactory.CreateInvestigationCoordinatorAgent();

// =====================================================
// 3. Create evidence retrieval executors
// =====================================================

var dispatcher = new InvestigationDispatcherExecutor();

var transactionEvidence = new TransactionEvidenceExecutor();

var serviceHealthEvidence = new ServiceHealthEvidenceExecutor();

var evidenceAggregator = new EvidenceAggregationExecutor();

// =====================================================
// 4. Create specialist prompt executors
// =====================================================

var transactionPrompt = new SpecialistEvidencePromptExecutor(
    "TransactionSpecialistPrompt",
    "transaction failure analysis specialist",
    "transaction");

var healthPrompt = new SpecialistEvidencePromptExecutor(
    "ServiceHealthSpecialistPrompt",
    "downstream service health specialist",
    "health");

// =====================================================
// 5. Create specialist AI executors
// =====================================================

var transactionAgentExecutor =
    new AgentAnalysisExecutor(
        "TransactionAnalysisExecutor",
        transactionAgent);

var serviceHealthAgentExecutor =
    new AgentAnalysisExecutor(
        "ServiceHealthAnalysisExecutor",
        serviceHealthAgent);

// =====================================================
// 6. Create specialist aggregation and coordinator
// =====================================================

var specialistAggregator =
    new SpecialistAnalysisAggregationExecutor();

var coordinatorPrompt =
    new CoordinatorPromptExecutor();

var coordinatorAgentExecutor =
    new AgentAnalysisExecutor(
        "InvestigationCoordinatorExecutor",
        coordinatorAgent);

// =====================================================
// 7. Build workflow
// =====================================================

WorkflowBuilder builder = new(dispatcher);

// Existing evidence retrieval: fan-out.
builder.AddFanOutEdge(
    dispatcher,
    [transactionEvidence, serviceHealthEvidence]);

// Existing evidence retrieval: fan-in.
builder.AddFanInBarrierEdge(
    [transactionEvidence, serviceHealthEvidence],
    evidenceAggregator);

// New: send aggregated evidence to both specialist branches.
builder.AddFanOutEdge(
    evidenceAggregator,
    [transactionPrompt, healthPrompt]);

// Each specialist analyses its own evidence.
builder.AddEdge(
    transactionPrompt,
    transactionAgentExecutor);

builder.AddEdge(
    healthPrompt,
    serviceHealthAgentExecutor);

// Wait for both specialist agents and aggregate their responses.
builder.AddFanInBarrierEdge(
    [transactionAgentExecutor, serviceHealthAgentExecutor],
    specialistAggregator);

// Prepare the coordinator prompt.
builder.AddEdge(
    specialistAggregator,
    coordinatorPrompt);

// Coordinator produces the final investigation.
builder.AddEdge(
    coordinatorPrompt,
    coordinatorAgentExecutor);

// Expose only the final coordinator response.
builder.WithOutputFrom(coordinatorAgentExecutor);

// =====================================================
// 8. Build workflow
// =====================================================

var workflow = builder
    .WithName("MultiAgentInvestigationWorkflow")
    .WithDescription(
        "Retrieves integration evidence, analyses it using " +
        "two specialist agents, and produces a consolidated " +
        "investigation using a coordinator agent.")
    .Build();

// =====================================================
// 9. Prepare investigation input
// =====================================================

var input = new InvestigationWorkflowContext
{
    EventId = Guid.NewGuid(),
    TransactionId = "TXN-20003",
    TraceId = "TRACE-20003",
    ServiceName = "warehouse-events-api",
    Environment = "QA"
};

// =====================================================
// 10. Execute workflow
// =====================================================

Console.WriteLine("==========================================");
Console.WriteLine("MULTI-AGENT INTEGRATION INVESTIGATION");
Console.WriteLine($"Model: {ollamaModelName}");
Console.WriteLine("Agents: 3");
Console.WriteLine("==========================================");

var stopwatch = Stopwatch.StartNew();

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
            Console.WriteLine(
                "========== FINAL INVESTIGATION REPORT ==========");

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
finally
{
    stopwatch.Stop();

    Console.WriteLine();
    Console.WriteLine("==========================================");
    Console.WriteLine(
        $"Total duration: {stopwatch.ElapsedMilliseconds} ms");
    Console.WriteLine("WORKFLOW FINISHED");
    Console.WriteLine("==========================================");

    httpClient.Dispose();
}
