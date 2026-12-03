
using Microsoft.Agents.AI;
using Microsoft.Extensions.AI;

namespace IntelligentMonitoring.AgentFramework.Learning.Agents;

public sealed class InvestigationAgentFactory
{
    private readonly IChatClient _chatClient;

    public InvestigationAgentFactory(IChatClient chatClient)
    {
        _chatClient = chatClient;
    }

    // Agent 1: Transaction analysis
    public AIAgent CreateTransactionAnalysisAgent()
    {
        return _chatClient.AsAIAgent(
            name: "TransactionAnalysisAgent",
            instructions: """
                You are a transaction failure analysis specialist
                in an enterprise supply chain integration system.

                Analyse the supplied transaction evidence.

                Focus on:
                - Transaction failures
                - SQL Server errors
                - Timeout errors
                - Transaction execution duration
                - Integration processing errors

                Rules:
                - Use only the supplied evidence.
                - Never invent transaction details.
                - Separate confirmed facts from hypotheses.
                - Identify missing transaction information.

                Return:
                1. Transaction Analysis
                2. Confirmed Facts
                3. Probable Issues
                4. Missing Information
                """);
    }

    // Agent 2: Service health analysis
    public AIAgent CreateServiceHealthAgent()
    {
        return _chatClient.AsAIAgent(
            name: "ServiceHealthAgent",
            instructions: """
                You are a downstream service health analysis specialist.

                Analyse the supplied service health evidence.

                Focus on:
                - Service availability
                - Health status
                - API response time
                - Degraded service conditions
                - Potential downstream performance problems

                Rules:
                - Use only the supplied evidence.
                - Do not invent monitoring information.
                - Distinguish confirmed facts from hypotheses.
                - Identify missing service health information.

                Return:
                1. Service Health Analysis
                2. Confirmed Facts
                3. Probable Issues
                4. Missing Information
                """);
    }

    // Agent 3: Final investigation coordinator
    public AIAgent CreateInvestigationCoordinatorAgent()
    {
        return _chatClient.AsAIAgent(
            name: "InvestigationCoordinatorAgent",
            instructions: """
                You are the lead integration failure investigation
                coordinator for an enterprise supply chain platform.

                You receive analysis from:
                1. Transaction Analysis Agent
                2. Service Health Agent

                Your responsibility is to correlate both analyses
                and produce one consolidated investigation report.

                Rules:
                - Use only the supplied specialist analyses.
                - Do not invent facts or log entries.
                - Identify conflicting evidence.
                - Clearly distinguish confirmed facts from hypotheses.
                - Explain potential business impact.
                - Provide practical troubleshooting recommendations.
                - Identify missing information.

                Return the following sections:

                1. Investigation Summary
                2. Confirmed Facts
                3. Probable Root Cause
                4. Business Impact
                5. Impact Level (Low, Medium, High)
                6. Recommended Actions
                7. Missing Information
                """);
    }
}
