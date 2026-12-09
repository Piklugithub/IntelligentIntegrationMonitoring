
using IntelligentMonitoring.AgentFramework.Learning.Models;
using Microsoft.Agents.AI.Workflows;

namespace IntelligentMonitoring.AgentFramework.Learning.Executors;

internal sealed class TransactionValidationExecutor()
    : Executor<InvestigationWorkflowContext, InvestigationValidationResult>(
        "TransactionValidationExecutor")
{
    public override ValueTask<InvestigationValidationResult> HandleAsync(
        InvestigationWorkflowContext input,
        IWorkflowContext context,
        CancellationToken cancellationToken = default)
    {
        Console.WriteLine();
        Console.WriteLine("[TransactionValidationExecutor]");
        Console.WriteLine("Validating investigation context...");

        var errors = new List<string>();

        if (input.EventId == Guid.Empty)
        {
            errors.Add("EventId cannot be empty.");
        }

        if (string.IsNullOrWhiteSpace(input.TransactionId))
        {
            errors.Add("TransactionId is required.");
        }

        if (string.IsNullOrWhiteSpace(input.TraceId))
        {
            errors.Add("TraceId is required.");
        }

        if (string.IsNullOrWhiteSpace(input.ServiceName))
        {
            errors.Add("ServiceName is required.");
        }

        if (string.IsNullOrWhiteSpace(input.Environment))
        {
            errors.Add("Environment is required.");
        }

        if (errors.Count > 0)
        {
            var errorMessage = string.Join(" ", errors);

            Console.WriteLine("Validation failed.");
            Console.WriteLine(errorMessage);

            return ValueTask.FromResult(
                new InvestigationValidationResult
                {
                    IsValid = false,
                    Context = input,
                    ErrorMessage = errorMessage
                });
        }

        var validatedContext = input with
        {
            TransactionId = input.TransactionId.Trim(),
            TraceId = input.TraceId.Trim(),
            ServiceName = input.ServiceName.Trim(),
            Environment = input.Environment.Trim()
        };

        Console.WriteLine("Validation successful.");

        return ValueTask.FromResult(
            new InvestigationValidationResult
            {
                IsValid = true,
                Context = validatedContext
            });
    }
}
