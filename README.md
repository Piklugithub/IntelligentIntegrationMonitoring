# Intelligent Integration Monitoring

**An AI-powered integration failure investigation and monitoring platform built with .NET, Apache Kafka, Grafana Loki, SQL Server, and Microsoft Agent Framework.**

## 1. Overview

Modern enterprise applications rely on multiple systems, APIs, databases, message brokers, and external services to exchange business-critical information.

In supply chain and retail environments, a single transaction may travel through several integration components before reaching its destination. When something fails, identifying the exact failure point can be difficult and time-consuming.

Engineers often need to:
- Search logs across multiple services.
- Correlate events using transaction IDs and trace IDs.
- Identify where a transaction failed.
- Understand the probable root cause.
- Determine the business impact.
- Decide what action should be taken next.

**Intelligent Integration Monitoring** aims to simplify this investigation process by collecting integration failure events, retrieving related logs, and using AI agents to analyze the available evidence.

The platform transforms raw integration failures into structured investigation reports containing probable root causes, supporting evidence, confidence levels, recommended actions, and information gaps.

## 2. Business Problem

Consider a retail supply chain integration:

```text
AS/400
   |
   v
Enterprise Service Bus
   |
   v
Warehouse Events API
   |
   v
Kafka
   |
   v
Blue Yonder WMS
```

Suppose an inventory update fails somewhere in this integration flow.

An engineer may need to investigate several questions:

- Did the source system send the event successfully?
- Did the API receive and process the request?
- Did schema validation fail?
- Was the event successfully published to Kafka?
- Did the downstream warehouse system consume the message?
- Which service generated the actual error?
- Is the failure caused by an application issue, data issue, or downstream dependency?

Traditional log investigation requires engineers to manually correlate information from multiple services.

This can increase incident investigation time, operational effort, and mean time to resolution (MTTR).

### Proposed Solution

Intelligent Integration Monitoring automates significant parts of this investigation process.

It retrieves relevant logs from Grafana Loki, correlates transaction evidence, and uses AI-powered analysis to produce an investigation report.

The objective is to help engineers identify probable failure causes faster and make better-informed operational decisions.

## 3. Key Features

### Integration Failure Event Ingestion
- Consumes integration failure events through Apache Kafka.
- Captures transaction IDs, trace IDs, error codes, service names, and failure timestamps.
- Persists failure events in SQL Server.
- Prevents duplicate event insertion using event identifiers.

### Automated Log Investigation
- Retrieves relevant logs from Grafana Loki.
- Searches using transaction identifiers and configured time windows.
- Collects logs from multiple services involved in a transaction.
- Builds a transaction investigation report.
- Organizes the available evidence into a chronological timeline.

### AI-Powered Failure Analysis
- Uses Microsoft Agent Framework to orchestrate AI-powered investigation.
- Integrates with locally hosted Ollama models.
- Uses specialist agents for transaction-level and service-health analysis.
- Uses a coordinator agent to consolidate specialist findings.
- Produces structured investigation results.

### Structured Investigation Reports

The AI analysis includes:

| Field | Description |
|---|---|
| Summary | Short explanation of the incident |
| Failure Stage | Identified integration stage |
| Probable Root Cause | Evidence-based root cause hypothesis |
| Root Cause Confidence | High, Medium, or Low |
| Business Impact | Known or potential business impact |
| Supporting Evidence | Relevant log evidence |
| Recommended Actions | Suggested diagnostic or resolution steps |
| Information Gaps | Missing evidence or unanswered questions |

### Reliable Background Processing
- Uses a .NET BackgroundService for investigation processing.
- Uses database-backed processing leases.
- Uses lease renewal heartbeats for long-running investigations.
- Supports retry scheduling with configurable delays.
- Handles expired processing leases.
- Tracks investigation processing status.
- Uses cancellation tokens for graceful interruption.

### Investigation Persistence
- Stores investigation reports and AI analysis in SQL Server.
- Maintains investigation status and retry information.
- Preserves event and transaction correlation details.

### Monitoring and Notifications
- Uses Grafana Loki as the log investigation source.
- Includes a separate notification subsystem for Slack integration.
- Supports an outbox-based notification delivery design.

## 4. High-Level Architecture

```mermaid
flowchart TD
    A[Integration Applications] --> B[Kafka Failure Topic]
    B --> C[Failure Event Consumer]
    C --> D[(SQL Server)]

    D --> E[Failure Investigation Worker]
    E --> F[Processing Lease and Heartbeat]

    E --> G[Loki Investigation Service]
    G --> H[Grafana Loki]

    G --> I[Transaction Investigation Report]
    I --> J[Microsoft Agent Framework]

    J --> K[Transaction Specialist Agent]
    J --> L[Service Health Specialist Agent]

    K --> M[Coordinator Agent]
    L --> M

    M --> N[Structured AI Analysis]
    N --> O[(SQL Server Investigation Records)]

    O --> P[Notification Subsystem]
    P --> Q[Slack Notifications]
```

## 5. Investigation Workflow

The current investigation workflow follows these steps:

1. An integration failure event is published to Kafka.
2. The Kafka consumer receives the event.
3. The event is persisted in SQL Server.
4. The background investigation worker polls for due events.
5. The worker atomically claims an event using a processing lease.
6. The investigation service retrieves relevant logs from Grafana Loki.
7. The logs are correlated and converted into a transaction investigation report.
8. The report is passed to the AI analysis service.
9. Microsoft Agent Framework orchestrates the specialist agents and coordinator.
10. The final structured analysis is saved in SQL Server.
11. The separate notification subsystem can process investigation results for notification delivery.

## 6. Microsoft Agent Framework Implementation

Microsoft Agent Framework is used to implement an agent-based investigation workflow.

The current multi-agent investigation design contains three agents.

### Transaction Specialist Agent

Responsible for examining transaction-level evidence.

Its responsibilities include:
- Understanding the transaction timeline.
- Identifying relevant errors and warnings.
- Finding the likely failure stage.
- Identifying transaction-level anomalies.
- Producing evidence-based findings.

### Service Health Specialist Agent

Responsible for examining service-level evidence.

Its responsibilities include:
- Reviewing service-related log patterns.
- Identifying service errors and abnormal behavior.
- Examining possible dependency-related failures.
- Highlighting service-health concerns.

### Coordinator Agent

Responsible for consolidating the specialist findings.

Its responsibilities include:
- Reviewing the specialist outputs.
- Identifying common findings.
- Reconciling differences between specialist conclusions.
- Producing a consolidated investigation result.
- Returning structured JSON output.

### Why Multi-Agent Architecture?

A single AI agent can perform a general investigation, but complex investigations may benefit from dividing responsibilities between specialized agents.

This approach provides:
- Clear separation of investigation responsibilities.
- More focused analysis.
- Independent specialist findings.
- Consolidated conclusions through a coordinator.

The architecture can also support different investigation strategies depending on incident complexity and processing requirements.

## 7. Technology Stack

| Category | Technology |
|---|---|
| Backend | C# / .NET |
| Background Processing | .NET BackgroundService |
| Messaging | Apache Kafka |
| Database | Microsoft SQL Server |
| ORM | Entity Framework Core |
| Log Aggregation | Grafana Loki |
| Monitoring | Grafana |
| AI Orchestration | Microsoft Agent Framework |
| Local LLM Runtime | Ollama |
| LLM Model | Qwen 2.5 3B |
| HTTP Communication | HttpClient |
| Logging | Microsoft.Extensions.Logging |

## 8. Reliability and Processing Design

Long-running AI investigations introduce additional operational challenges.

For example, an investigation may take several minutes when multiple agents are involved.

To avoid losing ownership of an event during long-running processing, the application uses a database-backed lease mechanism.

### Processing Lease

When a worker claims an event:
- A unique lease ID is generated.
- The event status changes to Processing.
- The lease expiry timestamp is stored.
- Only the worker holding the matching lease can complete the investigation.

### Lease Heartbeat

The worker periodically renews its lease while investigation processing is running.

This prevents a long-running investigation from being incorrectly treated as abandoned merely because its original lease duration has elapsed.

If lease renewal fails, the investigation is cancelled so that a worker that no longer owns the event cannot continue saving results.

### Retry Mechanism

Failed processing attempts can be rescheduled using configurable retry delays.

The current retry delay sequence is:

| Retry | Delay |
|---|---|
| 1 | 30 seconds |
| 2 | 1 minute |
| 3 | 2 minutes |
| 4 | 5 minutes |
| 5 | 10 minutes |

Expired processing leases can also be recovered by subsequent polling cycles.

## 9. Current Implementation Status

The following capabilities have been implemented or demonstrated in the project:

- Kafka-based integration failure event ingestion.
- SQL Server persistence of failure events.
- Duplicate event prevention.
- Background investigation processing.
- Grafana Loki log retrieval.
- Transaction-level log correlation.
- Structured transaction investigation reports.
- Ollama-based AI failure analysis.
- Microsoft Agent Framework integration.
- Specialist agent implementation.
- Coordinator agent implementation.
- Multi-agent investigation workflow.
- Database-backed processing leases.
- Lease heartbeat and renewal.
- Retry scheduling and failure handling.
- Investigation result persistence.
- Separate Slack notification subsystem.

## 10. Future Scope and Planned Enhancements

The platform is designed to evolve into a more comprehensive intelligent integration operations platform.

The following are potential future enhancements, not claims about currently implemented functionality.

### 10.1 Investigation Modes

Introduce configurable investigation strategies:

- **Standard Mode:** Use a single AI agent for straightforward failures.
- **Deep Investigation Mode:** Use multiple specialist agents and a coordinator for complex incidents.

This can help balance investigation quality, processing time, and model resource consumption.

### 10.2 Parallel Investigation Processing

Introduce controlled concurrent processing for multiple failure events.

Potential improvements:
- Multiple worker instances.
- Configurable concurrency limits.
- Database-backed distributed event claiming.
- Dedicated queues for different investigation priorities.
- Throughput and latency monitoring.

### 10.3 Intelligent Failure Classification

Automatically classify incidents into categories such as:
- API failures.
- Kafka publishing failures.
- Schema validation failures.
- Database connectivity issues.
- Authentication and authorization failures.
- Downstream dependency failures.
- Data quality issues.

### 10.4 Historical Incident Knowledge Base

Build a knowledge base from previously investigated incidents.

Potential capabilities:
- Search historical incidents.
- Find similar failure patterns.
- Reuse previously confirmed resolutions.
- Recommend fixes based on past investigations.
- Introduce Retrieval-Augmented Generation (RAG).

### 10.5 Automated Remediation

Introduce controlled remediation capabilities for known failure scenarios.

Examples:
- Trigger a retry for eligible failed operations.
- Validate service availability.
- Execute approved diagnostic actions.
- Notify responsible teams.
- Escalate unresolved incidents.

Any production remediation should include authorization, audit logging, safety checks, and approval controls.

### 10.6 Real-Time Monitoring Dashboard

Develop a centralized operational dashboard containing:
- Total integration failures.
- Pending investigations.
- Successful investigations.
- Failed investigations.
- Average investigation duration.
- Root cause distribution.
- Service-wise failure trends.
- AI analysis confidence distribution.
- Retry and processing statistics.

### 10.7 Advanced AI Capabilities

Potential future improvements:
- Model selection based on investigation complexity.
- Configurable LLM providers.
- Confidence calibration and evidence validation.
- Human-in-the-loop review.
- Agent execution tracing.
- Evaluation datasets for measuring AI analysis quality.
- Token usage and model latency monitoring.

### 10.8 Production Scalability and Resilience

Further improvements may include:
- Distributed worker deployment.
- Controlled parallelism and backpressure.
- Circuit breakers and timeout policies.
- Dead-letter event handling.
- Database indexing and query optimization.
- Observability for individual agent executions.
- Investigation SLA monitoring.
- Secure configuration and secrets management.

## 11. Project Objectives

The long-term objectives are to:

1. Reduce manual integration failure investigation effort.
2. Improve incident diagnosis time.
3. Correlate logs across distributed services.
4. Provide evidence-based root cause hypotheses.
5. Improve operational visibility.
6. Reuse historical incident knowledge.
7. Build a scalable foundation for AI-assisted integration operations.

## 12. Disclaimer

AI-generated investigation results are diagnostic recommendations based on the evidence supplied to the agents.

A probable root cause is not necessarily a confirmed root cause. Engineers should validate AI findings against actual system behavior and supporting evidence before applying production changes or remediation actions.

---

**Project:** IntelligentIntegrationMonitoring  
**Domain:** Enterprise Integration Monitoring and Failure Investigation  
**Primary Goal:** AI-assisted integration incident investigation using Microsoft Agent Framework.
