
using System.Text;
using System.Text.Json;
using IntelligentMonitoring.Application.Models.Investigations;
using Microsoft.Agents.AI;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using OllamaSharp;

namespace IntelligentMonitoring.Infrastructure.AI.AgentFramework.Agents;

public sealed class CoordinatorAgent
{
    private readonly AIAgent _agent;
    private readonly string _model;
    private readonly ILogger<CoordinatorAgent> _logger;

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true
    };

    public CoordinatorAgent(
        HttpClient httpClient,
        IConfiguration configuration,
        ILogger<CoordinatorAgent> logger)
    {
        _logger = logger;

        _model = configuration["Ollama:Model"]
            ?? throw new InvalidOperationException(
                "Ollama:Model configuration is missing.");

        IChatClient chatClient = new OllamaApiClient(
            httpClient,
            _model);

        _agent = chatClient.AsAIAgent(
            name: "InvestigationCoordinatorAgent",
            instructions: """
                You are the lead investigation coordinator for an
                enterprise supply chain integration monitoring platform.

                You receive findings from two specialist agents:

                1. Transaction Specialist:
                   Investigates transaction execution and failure stage.

                2. Service Health Specialist:
                   Investigates service-level errors and communication issues.

                Your responsibility is to combine their findings into
                one accurate and actionable investigation report.

                Rules:

                1. Use the supplied transaction evidence and specialist
                   findings only.
                2. Distinguish confirmed facts from hypotheses.
                3. Do not treat a specialist's hypothesis as a confirmed fact.
                4. Resolve conflicting findings carefully.
                5. Do not invent missing events, services or errors.
                6. Explain business impact only when supported by evidence.
                7. Recommend practical diagnostic and resolution actions.
                8. Identify important information gaps.
                9. RootCauseConfidence must be High, Medium or Low.
                10. Return only valid JSON without Markdown code fences.

                Return exactly these JSON properties:

                {
                  "summary": "Short investigation summary",
                  "failureStage": "Identified stage or Unknown",
                  "probableRootCause": "Evidence-based explanation",
                  "rootCauseConfidence": "High, Medium or Low",
                  "businessImpact": "Known impact or Unknown",
                  "supportingEvidence": [
                    "Evidence supporting the conclusion"
                  ],
                  "recommendedActions": [
                    "Practical diagnostic or resolution steps"
                  ],
                  "informationGaps": [
                    "Missing evidence or unanswered questions"
                  ]
                }
                """);
    }

    public async Task<FailureAnalysisResult> AnalyzeAsync(
        TransactionInvestigationReport investigation,
        string transactionFindings,
        string serviceHealthFindings,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(investigation);

        if (string.IsNullOrWhiteSpace(transactionFindings))
        {
            throw new ArgumentException(
                "Transaction specialist findings are required.",
                nameof(transactionFindings));
        }

        if (string.IsNullOrWhiteSpace(serviceHealthFindings))
        {
            throw new ArgumentException(
                "Service health specialist findings are required.",
                nameof(serviceHealthFindings));
        }

        var prompt = BuildPrompt(
            investigation,
            transactionFindings,
            serviceHealthFindings);

        _logger.LogInformation(
            "Coordinator Agent started for transaction {TransactionId}.",
            investigation.TransactionId);

        var response = await _agent.RunAsync(
            prompt,
            cancellationToken: cancellationToken);

        if (string.IsNullOrWhiteSpace(response.Text))
        {
            throw new InvalidOperationException(
                "Coordinator Agent returned an empty response.");
        }

        var json = ExtractJson(response.Text);

        var result =
            JsonSerializer.Deserialize<FailureAnalysisResult>(
                json,
                JsonOptions);

        if (result is null ||
            string.IsNullOrWhiteSpace(result.Summary))
        {
            throw new InvalidOperationException(
                "Coordinator Agent returned an incomplete analysis result.");
        }

        result.AnalysisStatus = "Completed";
        result.ModelName = _model;
        result.AnalyzedAtUtc = DateTimeOffset.UtcNow;

        _logger.LogInformation(
            "Coordinator Agent completed for transaction {TransactionId}.",
            investigation.TransactionId);

        return result;
    }

    private static string BuildPrompt(
        TransactionInvestigationReport investigation,
        string transactionFindings,
        string serviceHealthFindings)
    {
        var prompt = new StringBuilder();

        prompt.AppendLine(
            "Prepare the final investigation report for this transaction.");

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
            $"Error Count: {investigation.ErrorCount}");

        prompt.AppendLine(
            $"Warning Count: {investigation.WarningCount}");

        prompt.AppendLine(
            $"Failure Service: {investigation.FailureServiceName ?? "Unknown"}");

        prompt.AppendLine(
            $"Error Code: {investigation.ErrorCode ?? "Unknown"}");

        prompt.AppendLine();
        prompt.AppendLine("TRANSACTION SPECIALIST FINDINGS:");
        prompt.AppendLine(transactionFindings);

        prompt.AppendLine();
        prompt.AppendLine("SERVICE HEALTH SPECIALIST FINDINGS:");
        prompt.AppendLine(serviceHealthFindings);

        prompt.AppendLine();
        prompt.AppendLine(
            "Combine both specialist findings into one evidence-based " +
            "investigation report using the required JSON structure.");

        return prompt.ToString();
    }

    private static string ExtractJson(string content)
    {
        var trimmed = content.Trim();

        if (trimmed.StartsWith("```", StringComparison.Ordinal))
        {
            var firstNewLine = trimmed.IndexOf('\n');

            if (firstNewLine >= 0)
            {
                trimmed = trimmed[(firstNewLine + 1)..];
            }

            if (trimmed.EndsWith("```", StringComparison.Ordinal))
            {
                trimmed = trimmed[..^3];
            }
        }

        var start = trimmed.IndexOf('{');
        var end = trimmed.LastIndexOf('}');

        if (start < 0 || end <= start)
        {
            throw new JsonException(
                "No valid JSON object was found in the Coordinator response.");
        }

        return trimmed[start..(end + 1)];
    }
}
