
using IntelligentMonitoring.AgentFramework.Learning.Models;
using Microsoft.Agents.AI.Workflows;

namespace IntelligentMonitoring.AgentFramework.Learning.Executors;

internal sealed class InvestigationDispatcherExecutor()
    : Executor<InvestigationWorkflowContext, InvestigationWorkflowContext>(
        "InvestigationDispatcherExecutor")
{
    public override ValueTask<InvestigationWorkflowContext> HandleAsync(
        InvestigationWorkflowContext input,
        IWorkflowContext context,
        CancellationToken cancellationToken = default)
    {
        Console.WriteLine();
        Console.WriteLine("[InvestigationDispatcherExecutor]");
        Console.WriteLine("Dispatching investigation to independent branches.");

        return ValueTask.FromResult(input);
    }
}
