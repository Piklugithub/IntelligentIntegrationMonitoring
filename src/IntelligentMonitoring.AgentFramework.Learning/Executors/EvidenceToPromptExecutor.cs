
using System.Text;
using IntelligentMonitoring.AgentFramework.Learning.Models;
using Microsoft.Agents.AI.Workflows;

namespace IntelligentMonitoring.AgentFramework.Learning.Executors;

public sealed class EvidenceToPromptExecutor
    : Executor<EvidenceAggregationResult, string>
{
    public EvidenceToPromptExecutor()
        : base("EvidenceToPromptExecutor")
    {
    }

    public override ValueTask<string> HandleAsync(
        EvidenceAggregationResult input,
        IWorkflowContext context,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        if (!input.IsComplete)
        {
            throw new InvalidOperationException(
                $"Evidence collection is incomplete. " +
                $"Received {input.EvidenceCount} of {input.ExpectedEvidenceCount} results.");
        }

        var prompt = new StringBuilder();

        prompt.AppendLine("""
            You are an enterprise integration failure investigation assistant.

            Analyse only the evidence provided below.

            Rules:
            - Do not invent missing facts.
            - Clearly distinguish confirmed facts from hypotheses.
            - If evidence is insufficient, say so.
            - Explain the potential business impact.
            - Recommend practical troubleshooting actions.
            """);

        prompt.AppendLine();
        prompt.AppendLine("INVESTIGATION EVIDENCE:");

        foreach (var evidence in input.Evidence)
        {
            prompt.AppendLine();
            prompt.AppendLine($"Source: {evidence.Source}");
            prompt.AppendLine($"Transaction ID: {evidence.TransactionId}");
            prompt.AppendLine($"Successful: {evidence.IsSuccessful}");
            prompt.AppendLine($"Details: {evidence.Details}");
            prompt.AppendLine(
                $"Execution duration: {evidence.ExecutionDurationMs} ms");
        }

        prompt.AppendLine();
        prompt.AppendLine("""
            Return your investigation using these sections:
            1. What happened?
            2. Confirmed facts
            3. Probable root cause
            4. Potential business impact
            5. Recommended troubleshooting actions
            6. Missing information
            """);

        return ValueTask.FromResult(prompt.ToString());
    }
}
