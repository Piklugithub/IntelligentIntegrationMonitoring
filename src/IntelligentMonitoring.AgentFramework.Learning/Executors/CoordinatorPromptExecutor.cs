
using System.Text;
using IntelligentMonitoring.AgentFramework.Learning.Models;
using Microsoft.Agents.AI.Workflows;

namespace IntelligentMonitoring.AgentFramework.Learning.Executors;

public sealed class CoordinatorPromptExecutor
    : Executor<SpecialistAnalysisAggregationResult, string>
{
    public CoordinatorPromptExecutor()
        : base("CoordinatorPromptExecutor")
    {
    }

    public override ValueTask<string> HandleAsync(
        SpecialistAnalysisAggregationResult input,
        IWorkflowContext context,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        if (!input.IsComplete)
        {
            throw new InvalidOperationException(
                $"Specialist analyses are incomplete. " +
                $"Received {input.Analyses.Count} of " +
                $"{input.ExpectedResultCount} results.");
        }

        var prompt = new StringBuilder();

        prompt.AppendLine("""
            You are the lead enterprise integration investigation coordinator.

            Review the specialist analyses below and correlate their findings.

            Do not invent facts.
            Distinguish confirmed facts from hypotheses.
            Identify conflicting or missing evidence.
            Explain the potential business impact.
            Recommend practical troubleshooting actions.
            """);

        for (var i = 0; i < input.Analyses.Count; i++)
        {
            prompt.AppendLine();
            prompt.AppendLine($"SPECIALIST ANALYSIS {i + 1}:");
            prompt.AppendLine(input.Analyses[i]);
        }

        prompt.AppendLine();
        prompt.AppendLine("""
            Produce the final investigation report using these sections:

            1. Investigation Summary
            2. Confirmed Facts
            3. Probable Root Cause
            4. Business Impact
            5. Impact Level (Low, Medium, High)
            6. Recommended Actions
            7. Missing Information
            """);

        return ValueTask.FromResult(prompt.ToString());
    }
}
