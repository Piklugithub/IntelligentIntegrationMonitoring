
using IntelligentMonitoring.Application.Abstractions.Investigations;
using IntelligentMonitoring.Application.Models.Investigations;
using IntelligentMonitoring.Infrastructure.AI.AgentFramework.Agents;
using Microsoft.Agents.AI;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using OllamaSharp;
using System.Diagnostics;
using System.Text;
using System.Text.Json;

namespace IntelligentMonitoring.Infrastructure.AI.AgentFramework;

public sealed class AgentFrameworkFailureAnalysisService
    : IFailureAnalysisService
{
    private readonly AIAgent _agent;
    private readonly string _model;
    private readonly string _investigationMode;
    private readonly TransactionSpecialistAgent _transactionAgent;
    private readonly ServiceHealthSpecialistAgent _serviceHealthAgent;
    private readonly CoordinatorAgent _coordinatorAgent;
    private readonly ILogger<AgentFrameworkFailureAnalysisService> _logger;

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true
    };

    public AgentFrameworkFailureAnalysisService(
    HttpClient httpClient,
    IConfiguration configuration,
    ILogger<AgentFrameworkFailureAnalysisService> logger,
    TransactionSpecialistAgent transactionAgent,
    ServiceHealthSpecialistAgent serviceHealthAgent,
    CoordinatorAgent coordinatorAgent)
    {
        _logger = logger;

        _transactionAgent = transactionAgent;
        _serviceHealthAgent = serviceHealthAgent;
        _coordinatorAgent = coordinatorAgent;

        _model = configuration["Ollama:Model"]
            ?? throw new InvalidOperationException(
                "Ollama:Model configuration is missing.");

        _investigationMode =
            configuration["AI:InvestigationMode"] ?? "Standard";

        if (!string.Equals(
                _investigationMode,
                "Standard",
                StringComparison.OrdinalIgnoreCase) &&
            !string.Equals(
                _investigationMode,
                "Deep",
                StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidOperationException(
                $"Unsupported investigation mode: '{_investigationMode}'. " +
                "Supported modes: Standard, Deep.");
        }

        IChatClient chatClient = new OllamaApiClient(
            httpClient,
            _model);

        _agent = chatClient.AsAIAgent(
            name: "IntegrationInvestigationAgent",
            instructions: """
            You are an enterprise supply chain integration
            failure investigation specialist.

            Analyse only the supplied transaction evidence.

            Rules:
            1. Never invent log events, services, errors or timestamps.
            2. Distinguish confirmed facts from hypotheses.
            3. Do not claim a downstream system failed unless evidence supports it.
            4. Explain business impact only when supported by evidence.
            5. Recommend practical diagnostic actions.
            6. Identify missing information.
            7. Return only valid JSON. Do not use Markdown code fences.

            Return a JSON object with these properties:
            {
              "summary": "Short investigation summary",
              "failureStage": "Identified stage or Unknown",
              "probableRootCause": "Evidence-based explanation",
              "rootCauseConfidence": "High, Medium or Low",
              "businessImpact": "Known impact or Unknown",
              "supportingEvidence": ["Evidence from the timeline"],
              "recommendedActions": ["Diagnostic or resolution steps"],
              "informationGaps": ["Missing evidence or unanswered questions"]
            }
            """);
    }

    public async Task<FailureAnalysisResult> AnalyzeAsync(
        TransactionInvestigationReport investigation,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(investigation);

        if (!investigation.HasLogs || investigation.Timeline.Count == 0)
        {
            return new FailureAnalysisResult
            {
                AnalysisStatus = "InsufficientEvidence",
                Summary = "No transaction logs were available for AI analysis.",
                ProbableRootCause =
                    "Cannot determine from available evidence.",
                RootCauseConfidence = "Low",
                InformationGaps =
                [
                    "No matching transaction logs were returned by Loki."
                ],
                ModelName = _model,
                AnalyzedAtUtc = DateTimeOffset.UtcNow
            };
        }
        if (string.Equals(
        _investigationMode,
        "Deep",
        StringComparison.OrdinalIgnoreCase))
        {
            return await AnalyzeDeepAsync(
                investigation,
                cancellationToken);
        }

        var prompt = BuildPrompt(investigation);

        _logger.LogInformation(
            "Starting Agent Framework analysis. " +
            "TransactionId: {TransactionId}, " +
            "Model: {Model}, " +
            "InvestigationMode: {InvestigationMode}",
            investigation.TransactionId,
            _model,
            _investigationMode);

        try
        {
            var response = await _agent.RunAsync(
                prompt,
                cancellationToken: cancellationToken);

            var content = response.Text;

            if (string.IsNullOrWhiteSpace(content))
            {
                throw new InvalidOperationException(
                    "The AI agent returned an empty response.");
            }

            var json = ExtractJson(content);

            var result =
                JsonSerializer.Deserialize<FailureAnalysisResult>(
                    json,
                    JsonOptions);

            if (result is null ||
                string.IsNullOrWhiteSpace(result.Summary))
            {
                throw new InvalidOperationException(
                    "The AI agent returned an incomplete analysis result.");
            }

            // These values are assigned by the application,
            // not generated by the AI model.
            result.AnalysisStatus = "Completed";
            result.ModelName = _model;
            result.AnalyzedAtUtc = DateTimeOffset.UtcNow;

            _logger.LogInformation(
                "Agent Framework analysis completed for transaction {TransactionId}.",
                investigation.TransactionId);

            return result;
        }
        catch (JsonException ex)
        {
            _logger.LogError(
                ex,
                "Agent returned invalid JSON for transaction {TransactionId}.",
                investigation.TransactionId);

            throw new InvalidOperationException(
                "The AI agent returned invalid analysis JSON.",
                ex);
        }
        catch (OperationCanceledException)
            when (cancellationToken.IsCancellationRequested)
        {
            _logger.LogInformation(
                "AI analysis cancelled for transaction {TransactionId}.",
                investigation.TransactionId);

            throw;
        }
        catch (Exception ex)
        {
            _logger.LogError(
                ex,
                "Agent Framework analysis failed for transaction {TransactionId}.",
                investigation.TransactionId);

            throw;
        }
    }

    private static string BuildPrompt(
        TransactionInvestigationReport investigation)
    {
        var prompt = new StringBuilder();

        prompt.AppendLine(
            "Investigate this supply chain integration transaction.");

        prompt.AppendLine();
        prompt.AppendLine(
            $"TransactionId: {investigation.TransactionId}");

        prompt.AppendLine($"Status: {investigation.Status}");
        prompt.AppendLine($"HasFailures: {investigation.HasFailures}");
        prompt.AppendLine($"TotalLogs: {investigation.TotalLogs}");
        prompt.AppendLine($"ErrorCount: {investigation.ErrorCount}");
        prompt.AppendLine($"WarningCount: {investigation.WarningCount}");

        prompt.AppendLine(
            $"ServicesInvolved: {string.Join(", ", investigation.ServicesInvolved)}");

        prompt.AppendLine();
        prompt.AppendLine("Transaction timeline:");

        foreach (var entry in investigation.Timeline)
        {
            prompt.AppendLine(
                $"{entry.Timestamp:O} | " +
                $"{entry.ServiceName} | " +
                $"{entry.Level} | " +
                $"{entry.EventType} | " +
                $"{entry.Status} | " +
                $"{entry.ErrorCode} | " +
                $"{entry.Message}");
        }

        prompt.AppendLine();
        prompt.AppendLine(
            "Analyse the evidence and return the requested JSON object.");

        return prompt.ToString();
    }

    private static string ExtractJson(string content)
    {
        var trimmed = content.Trim();

        // Handle models that occasionally return JSON
        // inside Markdown code fences.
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
                "No valid JSON object was found in the AI response.");
        }

        return trimmed[start..(end + 1)];
    }


    private async Task<FailureAnalysisResult> AnalyzeDeepAsync(
        TransactionInvestigationReport investigation,
        CancellationToken cancellationToken)
    {
        var totalStopwatch = Stopwatch.StartNew();

        var transactionId = investigation.TransactionId;

        _logger.LogInformation(
            "Deep investigation started. TransactionId: {TransactionId}",
            transactionId);

        try
        {
            // Step 1: Transaction Specialist
            var transactionFindings = await ExecuteAgentAsync(
                "TransactionSpecialist",
                transactionId,
                ct => _transactionAgent.AnalyzeAsync(investigation, ct),
                cancellationToken);

            // Step 2: Service Health Specialist
            var serviceHealthFindings = await ExecuteAgentAsync(
                "ServiceHealthSpecialist",
                transactionId,
                ct => _serviceHealthAgent.AnalyzeAsync(investigation, ct),
                cancellationToken);

            // Step 3: Coordinator
            var finalResult = await ExecuteAgentAsync(
                "Coordinator",
                transactionId,
                ct => _coordinatorAgent.AnalyzeAsync(
                    investigation,
                    transactionFindings,
                    serviceHealthFindings,
                    ct),
                cancellationToken);

            totalStopwatch.Stop();

            _logger.LogInformation(
                "Deep investigation completed. TransactionId: {TransactionId}, TotalDurationMs: {DurationMs}",
                transactionId,
                totalStopwatch.ElapsedMilliseconds);

            return finalResult;
        }
        catch (Exception ex)
        {
            totalStopwatch.Stop();

            _logger.LogError(
                ex,
                "Deep investigation failed. TransactionId: {TransactionId}, TotalDurationMs: {DurationMs}",
                transactionId,
                totalStopwatch.ElapsedMilliseconds);

            throw;
        }
    }



    private async Task<T> ExecuteAgentAsync<T>(
        string agentName,
        string transactionId,
        Func<CancellationToken, Task<T>> execute,
        CancellationToken cancellationToken)
    {
        var stopwatch = Stopwatch.StartNew();

        _logger.LogInformation(
            "Agent execution started. TransactionId: {TransactionId}, Agent: {AgentName}",
            transactionId,
            agentName);

        try
        {
            var result = await execute(cancellationToken);

            stopwatch.Stop();

            _logger.LogInformation(
                "Agent execution completed. TransactionId: {TransactionId}, Agent: {AgentName}, Status: Completed, DurationMs: {DurationMs}",
                transactionId,
                agentName,
                stopwatch.ElapsedMilliseconds);

            return result;
        }
        catch (OperationCanceledException)
            when (cancellationToken.IsCancellationRequested)
        {
            stopwatch.Stop();

            _logger.LogWarning(
                "Agent execution cancelled. TransactionId: {TransactionId}, Agent: {AgentName}, DurationMs: {DurationMs}",
                transactionId,
                agentName,
                stopwatch.ElapsedMilliseconds);

            throw;
        }
        catch (Exception ex)
        {
            stopwatch.Stop();

            _logger.LogError(
                ex,
                "Agent execution failed. TransactionId: {TransactionId}, Agent: {AgentName}, DurationMs: {DurationMs}",
                transactionId,
                agentName,
                stopwatch.ElapsedMilliseconds);

            throw;
        }
    }

}
