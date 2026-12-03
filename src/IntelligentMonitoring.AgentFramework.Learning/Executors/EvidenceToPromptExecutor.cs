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
                $"Received {input.EvidenceCount} of " +
                $"{input.ExpectedEvidenceCount} results.");
        }

        var prompt = new StringBuilder();

        prompt.AppendLine("""
            You are an enterprise supply chain integration
            failure investigation specialist.

            Analyse only the evidence supplied below.

            Rules:
            - Never invent transaction details or log entries.
            - Distinguish confirmed facts from probable causes.
            - Explain potential business impact.
            - Recommend practical troubleshooting actions.
            - Identify missing information.
            - Do not treat assumptions as confirmed facts.
            - If evidence is insufficient, clearly say so.
            - Return ONLY valid JSON.
            - Do not use Markdown code fences.
            - Do not add explanations outside the JSON.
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
            Return a JSON object with exactly these properties:

            {
              "investigationSummary": "Short investigation summary",
              "confirmedFacts": [
                "Fact supported by the evidence"
              ],
              "probableRootCause": "Probable cause or insufficient evidence",
              "businessImpact": "Potential business impact",
              "recommendedActions": [
                "Practical troubleshooting action"
              ],
              "missingInformation": [
                "Information required but not available"
              ],
              "impactLevel": "Low, Medium, High, or Unknown"
            }

            Ensure that:
            - All properties are present.
            - confirmedFacts, recommendedActions and missingInformation
              are JSON arrays of strings.
            - impactLevel is one of Low, Medium, High, or Unknown.
            - The JSON is syntactically valid.
            """);

        return ValueTask.FromResult(prompt.ToString());
    }
}