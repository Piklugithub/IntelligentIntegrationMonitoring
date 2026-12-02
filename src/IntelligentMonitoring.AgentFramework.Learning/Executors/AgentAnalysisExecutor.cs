
using Microsoft.Agents.AI;
using Microsoft.Agents.AI.Workflows;

namespace IntelligentMonitoring.AgentFramework.Learning.Executors;

public sealed class AgentAnalysisExecutor : Executor<string, string>
{
    private readonly AIAgent _agent;

    public AgentAnalysisExecutor(AIAgent agent)
        : base("AgentAnalysisExecutor")
    {
        _agent = agent;
    }

    public override async ValueTask<string> HandleAsync(
        string input,
        IWorkflowContext context,
        CancellationToken cancellationToken = default)
    {
        Console.WriteLine();
        Console.WriteLine("[AgentAnalysisExecutor]");
        Console.WriteLine("Sending investigation evidence to AI...");

        var response = await _agent.RunAsync(
            input,
            cancellationToken: cancellationToken);

        Console.WriteLine("AI analysis completed.");

        return response.Text;
    }
}
