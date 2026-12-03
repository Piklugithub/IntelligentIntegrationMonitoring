
using Microsoft.Agents.AI;
using Microsoft.Agents.AI.Workflows;

namespace IntelligentMonitoring.AgentFramework.Learning.Executors;

public sealed class AgentAnalysisExecutor
    : Executor<string, string>
{
    private readonly AIAgent _agent;

    public AgentAnalysisExecutor(
        string executorId,
        AIAgent agent)
        : base(executorId)
    {
        _agent = agent;
    }

    public override async ValueTask<string> HandleAsync(
        string input,
        IWorkflowContext context,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        Console.WriteLine();
        Console.WriteLine($"Starting agent: {Id}");

        var response = await _agent.RunAsync(
            input,
            cancellationToken: cancellationToken);

        Console.WriteLine($"Completed agent: {Id}");

        return response.Text;
    }
}
