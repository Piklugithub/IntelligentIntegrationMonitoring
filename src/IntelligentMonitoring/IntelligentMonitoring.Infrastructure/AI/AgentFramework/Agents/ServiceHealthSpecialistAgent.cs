
using System.Text;
using IntelligentMonitoring.Application.Models.Investigations;
using Microsoft.Agents.AI;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using OllamaSharp;

namespace IntelligentMonitoring.Infrastructure.AI.AgentFramework.Agents;

public sealed class ServiceHealthSpecialistAgent
{
    private readonly AIAgent _agent;
    private readonly ILogger<ServiceHealthSpecialistAgent> _logger;

    public ServiceHealthSpecialistAgent(
        HttpClient httpClient,
        IConfiguration configuration,
        ILogger<ServiceHealthSpecialistAgent> logger)
    {
        _logger = logger;

        var model = configuration["Ollama:Model"]
            ?? throw new InvalidOperationException(
                "Ollama:Model configuration is missing.");

        IChatClient chatClient = new OllamaApiClient(
            httpClient,
            model);

        _agent = chatClient.AsAIAgent(
            name: "ServiceHealthSpecialistAgent",
            instructions: """
                You are a service health investigation specialist
                for an enterprise supply chain integration platform.

                Your responsibility is to investigate the health and
                behavior of services involved in a transaction.

                Analyse the supplied logs and identify service-level
                problems that may have contributed to the failure.

                Rules:

                1. Analyse only the supplied evidence.
                2. Identify services reporting errors or warnings.
                3. Look for repeated errors from the same service.
                4. Examine available processing durations.
                5. Identify possible communication or timeout issues
                   only when supported by evidence.
                6. Do not assume a service is unhealthy just because
                   another service reported a failure.
                7. Do not claim a downstream service failed unless
                   the supplied evidence supports that conclusion.
                8. Distinguish confirmed facts from hypotheses.
                9. Identify missing diagnostic information.

                Return your findings using this structure:

                Service Health Summary:
                Services With Errors:
                Repeated Error Patterns:
                Performance Observations:
                Possible Communication Issues:
                Probable Service-Level Root Cause:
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
            return "Service health investigation could not be completed " +
                   "because no service log evidence was available.";
        }

        var prompt = BuildPrompt(investigation);

        _logger.LogInformation(
            "Service Health Specialist started for transaction {TransactionId}.",
            investigation.TransactionId);

        var response = await _agent.RunAsync(
            prompt,
            cancellationToken: cancellationToken);

        var result = response.Text;

        if (string.IsNullOrWhiteSpace(result))
        {
            throw new InvalidOperationException(
                "Service Health Specialist returned an empty response.");
        }

        _logger.LogInformation(
            "Service Health Specialist completed for transaction {TransactionId}.",
            investigation.TransactionId);

        return result;
    }

    private static string BuildPrompt(
        TransactionInvestigationReport investigation)
    {
        var prompt = new StringBuilder();

        prompt.AppendLine(
            "Investigate the health of services involved in this transaction.");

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
            $"Services Involved: {string.Join(", ", investigation.ServicesInvolved)}");

        prompt.AppendLine();
        prompt.AppendLine("Service Logs:");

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
            "Analyse the service-level evidence and provide your findings.");

        return prompt.ToString();
    }
}
