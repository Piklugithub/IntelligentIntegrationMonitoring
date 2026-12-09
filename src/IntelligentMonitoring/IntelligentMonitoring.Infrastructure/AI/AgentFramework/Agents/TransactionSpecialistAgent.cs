
using System.Text;
using IntelligentMonitoring.Application.Models.Investigations;
using Microsoft.Agents.AI;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using OllamaSharp;

namespace IntelligentMonitoring.Infrastructure.AI.AgentFramework.Agents;

public sealed class TransactionSpecialistAgent
{
    private readonly AIAgent _agent;
    private readonly ILogger<TransactionSpecialistAgent> _logger;

    public TransactionSpecialistAgent(
        HttpClient httpClient,
        IConfiguration configuration,
        ILogger<TransactionSpecialistAgent> logger)
    {
        _logger = logger;

        var model = configuration["Ollama:Model"]
            ?? throw new InvalidOperationException(
                "Ollama:Model configuration is missing.");

        IChatClient chatClient = new OllamaApiClient(
            httpClient,
            model);

        _agent = chatClient.AsAIAgent(
            name: "TransactionSpecialistAgent",
            instructions: """
                You are a transaction investigation specialist
                for an enterprise supply chain integration system.

                Your responsibility is to investigate transaction
                execution history and identify where and why a
                transaction may have failed.

                Rules:

                1. Analyse only the supplied transaction evidence.
                2. Examine the timeline in chronological order.
                3. Identify the first confirmed failure event.
                4. Identify the service where the failure occurred.
                5. Distinguish confirmed facts from hypotheses.
                6. Never invent missing events, services or errors.
                7. Do not assume that a downstream service failed
                   unless the supplied evidence confirms it.
                8. Identify missing information.

                Return your findings in the following structure:

                Transaction Summary:
                Failure Stage:
                Confirmed Failure:
                Probable Root Cause:
                Root Cause Confidence:
                Supporting Evidence:
                Missing Information:
                """);
    }

    public async Task<string> AnalyzeAsync(
        TransactionInvestigationReport investigation,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(investigation);

        if (!investigation.HasLogs ||
            investigation.Timeline.Count == 0)
        {
            return "Transaction investigation could not be completed " +
                   "because no transaction timeline evidence was available.";
        }

        var prompt = BuildPrompt(investigation);

        _logger.LogInformation(
            "Transaction Specialist started for transaction {TransactionId}.",
            investigation.TransactionId);

        var response = await _agent.RunAsync(
            prompt,
            cancellationToken: cancellationToken);

        var result = response.Text;

        if (string.IsNullOrWhiteSpace(result))
        {
            throw new InvalidOperationException(
                "Transaction Specialist returned an empty response.");
        }

        _logger.LogInformation(
            "Transaction Specialist completed for transaction {TransactionId}.",
            investigation.TransactionId);

        return result;
    }

    private static string BuildPrompt(
        TransactionInvestigationReport investigation)
    {
        var prompt = new StringBuilder();

        prompt.AppendLine("Investigate the following transaction.");
        prompt.AppendLine();

        prompt.AppendLine(
            $"Transaction ID: {investigation.TransactionId}");

        prompt.AppendLine(
            $"Transaction Status: {investigation.Status}");

        prompt.AppendLine(
            $"Has Failures: {investigation.HasFailures}");

        prompt.AppendLine(
            $"Total Logs: {investigation.TotalLogs}");

        prompt.AppendLine(
            $"Information Count: {investigation.InformationCount}");

        prompt.AppendLine(
            $"Warning Count: {investigation.WarningCount}");

        prompt.AppendLine(
            $"Error Count: {investigation.ErrorCount}");

        prompt.AppendLine(
            $"First Log At: {investigation.FirstLogAt}");

        prompt.AppendLine(
            $"Last Log At: {investigation.LastLogAt}");

        prompt.AppendLine(
            $"Failure Timestamp: {investigation.FailureTimestamp}");

        prompt.AppendLine(
            $"Failure Service: {investigation.FailureServiceName}");

        prompt.AppendLine(
            $"Error Code: {investigation.ErrorCode}");

        prompt.AppendLine(
            $"Failure Message: {investigation.FailureMessage}");

        prompt.AppendLine(
            $"Services Involved: {string.Join(", ", investigation.ServicesInvolved)}");

        prompt.AppendLine();
        prompt.AppendLine("Transaction Timeline:");

        foreach (var entry in investigation.Timeline
                     .OrderBy(x => x.Timestamp))
        {
            prompt.AppendLine(
                $"Timestamp: {entry.Timestamp:O} | " +
                $"Service: {entry.ServiceName ?? "Unknown"} | " +
                $"Level: {entry.Level} | " +
                $"Event: {entry.EventType ?? "Unknown"} | " +
                $"Status: {entry.Status ?? "Unknown"} | " +
                $"Error Code: {entry.ErrorCode ?? "None"} | " +
                $"Duration: {entry.DurationMs?.ToString() ?? "Unknown"} ms | " +
                $"Message: {entry.Message}");
        }

        prompt.AppendLine();
        prompt.AppendLine(
            "Analyse the transaction timeline and provide your findings.");

        return prompt.ToString();
    }
}
