
using IntelligentMonitoring.AgentFramework.Learning.Executors;
using IntelligentMonitoring.AgentFramework.Learning.Models;
using Microsoft.Agents.AI.Workflows;

// 1. Create executors.
var validationExecutor = new TransactionValidationExecutor();

var preparationExecutor =
    new InvestigationPreparationExecutor();

var validationFailureExecutor =
    new ValidationFailureExecutor();

// 2. Create workflow builder.
WorkflowBuilder builder = new(validationExecutor);

// 3. Configure conditional routing.

builder.AddSwitch(
    validationExecutor,
    switchBuilder => switchBuilder

        // Valid input: continue investigation.
        .AddCase<InvestigationValidationResult>(
            result => result.IsValid,
            preparationExecutor)

        // Invalid input: handle validation failure.
        .AddCase<InvestigationValidationResult>(
            result => !result.IsValid,
            validationFailureExecutor)
);


// 4. Both branches can produce the final workflow output.
builder.WithOutputFrom(
    preparationExecutor,
    validationFailureExecutor);

// 5. Build workflow.
var workflow = builder
    .WithName("ConditionalInvestigationWorkflow")
    .WithDescription(
        "Validates investigation context and routes execution based on the result.")
    .Build();

// 6. Prepare input.
var input = new InvestigationWorkflowContext
{
    EventId = Guid.NewGuid(),
    TransactionId = "",
    TraceId = "TRACE-20003",
    ServiceName = "warehouse-events-api",
    Environment = "QA"
};

Console.WriteLine("========================================");
Console.WriteLine("CONDITIONAL INVESTIGATION WORKFLOW");
Console.WriteLine("========================================");

Console.WriteLine($"Transaction: {input.TransactionId}");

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
            output.Data is InvestigationPreparationResult result)
        {
            Console.WriteLine();
            Console.WriteLine("========== FINAL RESULT ==========");
            Console.WriteLine($"Status: {result.Status}");
            Console.WriteLine($"Transaction ID: {result.TransactionId}");
            Console.WriteLine($"Message: {result.Message}");
        }
    }
}
catch (Exception ex)
{
    Console.WriteLine("Workflow execution failed.");
    Console.WriteLine($"Exception: {ex.GetType().Name}");
    Console.WriteLine(ex.Message);
}

Console.WriteLine();
Console.WriteLine("WORKFLOW FINISHED");
