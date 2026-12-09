
using IntelligentMonitoring.Application.Abstractions.Investigations;
using IntelligentMonitoring.Application.Abstractions.Logging;
using IntelligentMonitoring.Infrastructure.AI.AgentFramework;
using IntelligentMonitoring.Infrastructure.AI.Ollama;
using IntelligentMonitoring.Infrastructure.Logging.Loki;
using Microsoft.Extensions.Configuration;
using IntelligentMonitoring.Infrastructure.AI.AgentFramework.Agents;
using Microsoft.Extensions.DependencyInjection;

namespace IntelligentMonitoring.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        var lokiBaseUrl = configuration["Loki:BaseUrl"]
            ?? throw new InvalidOperationException(
                "Loki:BaseUrl configuration is missing.");

        var ollamaBaseUrl = configuration["Ollama:BaseUrl"]
            ?? throw new InvalidOperationException(
                "Ollama:BaseUrl configuration is missing.");

        var ollamaTimeout = configuration.GetValue<int>(
            "Ollama:TimeoutSeconds",
            120);

        // SQL Server and repositories.
        services.AddMonitoringPersistence(configuration);

        // Select AI implementation.
        var aiProvider = configuration["AI:Provider"] ?? "Ollama";

        switch (aiProvider.Trim())
        {
            case "Ollama":

                services.AddHttpClient<
                    IFailureAnalysisService,
                    OllamaFailureAnalysisService>(
                    client =>
                    {
                        client.BaseAddress = new Uri(ollamaBaseUrl);
                        client.Timeout =
                            TimeSpan.FromSeconds(ollamaTimeout);
                    });

                break;

            case "AgentFramework":

                services.AddHttpClient<
                    IFailureAnalysisService,
                    AgentFrameworkFailureAnalysisService>(
                    client =>
                    {
                        client.BaseAddress = new Uri(ollamaBaseUrl);
                        client.Timeout =
                            TimeSpan.FromSeconds(ollamaTimeout);
                    });

                break;

            default:

                throw new InvalidOperationException(
                    $"Unsupported AI provider: '{aiProvider}'. " +
                    "Supported providers: Ollama, AgentFramework.");
        }

        // Loki.
        services.AddHttpClient<
            ILokiLogRepository,
            LokiLogRepository>(
            client =>
            {
                client.BaseAddress = new Uri(lokiBaseUrl);
                client.Timeout = TimeSpan.FromSeconds(30);
            });

        services.AddHttpClient<TransactionSpecialistAgent>(
            client =>
            {
                client.BaseAddress = new Uri(ollamaBaseUrl);
                client.Timeout = TimeSpan.FromSeconds(ollamaTimeout);
            });

        services.AddHttpClient<ServiceHealthSpecialistAgent>(
            client =>
            {
                client.BaseAddress = new Uri(ollamaBaseUrl);
                client.Timeout = TimeSpan.FromSeconds(ollamaTimeout);
            });

        services.AddHttpClient<CoordinatorAgent>(
            client =>
            {
                client.BaseAddress = new Uri(ollamaBaseUrl);
                client.Timeout = TimeSpan.FromSeconds(ollamaTimeout);
            });
        return services;
    }
}
