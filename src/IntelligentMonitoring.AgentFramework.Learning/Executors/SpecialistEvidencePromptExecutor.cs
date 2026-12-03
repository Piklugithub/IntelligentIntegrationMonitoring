
using System.Text;
using IntelligentMonitoring.AgentFramework.Learning.Models;
using Microsoft.Agents.AI.Workflows;

namespace IntelligentMonitoring.AgentFramework.Learning.Executors;

public sealed class SpecialistEvidencePromptExecutor
    : Executor<EvidenceAggregationResult, string>
{
    private readonly string _sourceKeyword;
    private readonly string _specialistName;

    public SpecialistEvidencePromptExecutor(
        string executorId,
        string specialistName,
        string sourceKeyword)
        : base(executorId)
    {
        _specialistName = specialistName;
        _sourceKeyword = sourceKeyword;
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
                "Evidence collection is incomplete.");
        }

        var matchingEvidence = input.Evidence
            .Where(e =>
                e.Source.Contains(
                    _sourceKeyword,
                    StringComparison.OrdinalIgnoreCase))
            .ToList();

        var prompt = new StringBuilder();

        prompt.AppendLine(
            $"You are the {_specialistName}.");

        prompt.AppendLine(
            "Analyse only the evidence provided below.");

        prompt.AppendLine(
            "Do not invent facts. Distinguish confirmed facts from hypotheses.");

        if (matchingEvidence.Count == 0)
        {
            prompt.AppendLine(
                $"No evidence matching source keyword '{_sourceKeyword}' was found.");

            prompt.AppendLine(
                "Clearly report that the required evidence is missing.");
        }

        foreach (var evidence in matchingEvidence)
        {
            prompt.AppendLine();
            prompt.AppendLine($"Source: {evidence.Source}");
            prompt.AppendLine($"Transaction ID: {evidence.TransactionId}");
            prompt.AppendLine($"Successful: {evidence.IsSuccessful}");
            prompt.AppendLine($"Details: {evidence.Details}");
            prompt.AppendLine(
                $"Execution duration: {evidence.ExecutionDurationMs} ms");
        }

        return ValueTask.FromResult(prompt.ToString());
    }
}
