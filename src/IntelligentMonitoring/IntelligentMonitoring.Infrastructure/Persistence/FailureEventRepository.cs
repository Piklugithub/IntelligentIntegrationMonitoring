
using IntelligentMonitoring.Application.Abstractions.Investigations;
using IntelligentMonitoring.Application.Models.Investigations;
using IntelligentMonitoring.Contracts.Events;
using IntelligentMonitoring.Infrastructure.Persistence.Entities;
using Microsoft.EntityFrameworkCore;

namespace IntelligentMonitoring.Infrastructure.Persistence;

public sealed class FailureEventRepository(
    MonitoringDbContext dbContext)
    : IFailureEventRepository
{
    public async Task<bool> SaveIfNotExistsAsync(
        IntegrationFailureEvent failureEvent,
        CancellationToken cancellationToken = default)
    {
        var alreadyExists = await dbContext.IntegrationFailures
            .AnyAsync(
                x => x.EventId == failureEvent.EventId,
                cancellationToken);

        if (alreadyExists)
            return false;

        var now = DateTimeOffset.UtcNow;

        var entity = new IntegrationFailureEntity
        {
            EventId = failureEvent.EventId,
            EventVersion = failureEvent.EventVersion,
            OccurredAtUtc = failureEvent.OccurredAtUtc,
            ServiceName = failureEvent.ServiceName,
            Environment = failureEvent.Environment,
            IntegrationType = failureEvent.IntegrationType,
            TransactionId = failureEvent.TransactionId,
            TraceId = failureEvent.TraceId,
            ErrorCode = failureEvent.ErrorCode,
            ErrorMessage = failureEvent.ErrorMessage,

            InvestigationStatus = "Pending",
            RetryCount = 0,
            NextRetryAtUtc = now,
            LastAttemptAtUtc = null,
            ProcessingLeaseExpiresAtUtc = null,
            LeaseId = null,
            LastError = null,
            CompletedAtUtc = null,

            ProcessedAtUtc = now
        };

        dbContext.IntegrationFailures.Add(entity);

        await dbContext.SaveChangesAsync(cancellationToken);

        return true;
    }

    public async Task<IReadOnlyList<FailureEventWorkItem>>
        GetDueEventsAsync(
            int batchSize,
            DateTimeOffset now,
            CancellationToken cancellationToken = default)
    {
        if (batchSize <= 0)
            throw new ArgumentOutOfRangeException(nameof(batchSize));

        var events = await dbContext.IntegrationFailures
            .AsNoTracking()
            .Where(x =>
                (
                    (x.InvestigationStatus == "Pending" ||
                     x.InvestigationStatus == "Retrying") &&
                    (x.NextRetryAtUtc == null ||
                     x.NextRetryAtUtc <= now)
                )
                ||
                (
                    x.InvestigationStatus == "Processing" &&
                    x.ProcessingLeaseExpiresAtUtc != null &&
                    x.ProcessingLeaseExpiresAtUtc <= now
                ))
            .OrderBy(x => x.NextRetryAtUtc)
            .ThenBy(x => x.ProcessedAtUtc)
            .Take(batchSize)
            .Select(x => new FailureEventWorkItem
            {
                EventId = x.EventId,
                EventVersion = x.EventVersion,
                OccurredAtUtc = x.OccurredAtUtc,
                ServiceName = x.ServiceName,
                Environment = x.Environment,
                IntegrationType = x.IntegrationType,
                TransactionId = x.TransactionId,
                TraceId = x.TraceId,
                ErrorCode = x.ErrorCode,
                ErrorMessage = x.ErrorMessage,
                RetryCount = x.RetryCount
            })
            .ToListAsync(cancellationToken);

        return events;
    }

    public async Task<Guid?> MarkProcessingAsync(
        Guid eventId,
        DateTimeOffset leaseExpiresAtUtc,
        CancellationToken cancellationToken = default)
    {
        var now = DateTimeOffset.UtcNow;

        if (leaseExpiresAtUtc <= now)
        {
            throw new ArgumentException(
                "Lease expiry must be in the future.",
                nameof(leaseExpiresAtUtc));
        }

        var leaseId = Guid.NewGuid();

        var affectedRows = await dbContext.IntegrationFailures
            .Where(x =>
                x.EventId == eventId &&
                (
                    (
                        (x.InvestigationStatus == "Pending" ||
                         x.InvestigationStatus == "Retrying") &&
                        (x.NextRetryAtUtc == null ||
                         x.NextRetryAtUtc <= now)
                    )
                    ||
                    (
                        x.InvestigationStatus == "Processing" &&
                        x.ProcessingLeaseExpiresAtUtc != null &&
                        x.ProcessingLeaseExpiresAtUtc <= now
                    )
                ))
            .ExecuteUpdateAsync(
                setters => setters
                    .SetProperty(
                        x => x.InvestigationStatus,
                        "Processing")
                    .SetProperty(
                        x => x.LastAttemptAtUtc,
                        now)
                    .SetProperty(
                        x => x.NextRetryAtUtc,
                        (DateTimeOffset?)null)
                    .SetProperty(
                        x => x.ProcessingLeaseExpiresAtUtc,
                        leaseExpiresAtUtc)
                    .SetProperty(
                        x => x.LeaseId,
                        leaseId)
                .SetProperty(
                    x => x.CompletedAtUtc,
                    (DateTimeOffset?)null),
                cancellationToken);

        return affectedRows == 1 ? leaseId : null;
    }

    public async Task ScheduleRetryAsync(
        Guid eventId,
        Guid leaseId,
        DateTimeOffset nextRetryAtUtc,
        string? lastError,
        CancellationToken cancellationToken = default)
    {
        var affectedRows = await dbContext.IntegrationFailures
            .Where(x =>
                x.EventId == eventId &&
                x.InvestigationStatus == "Processing" &&
                x.LeaseId == leaseId)
            .ExecuteUpdateAsync(
                setters => setters
                    .SetProperty(
                        x => x.InvestigationStatus,
                        "Retrying")
                    .SetProperty(
                        x => x.RetryCount,
                        x => x.RetryCount + 1)
                    .SetProperty(
                        x => x.NextRetryAtUtc,
                        nextRetryAtUtc)
                    .SetProperty(
                        x => x.LastError,
                        lastError)
                    .SetProperty(
                        x => x.ProcessingLeaseExpiresAtUtc,
                        (DateTimeOffset?)null)
                    .SetProperty(
                        x => x.LeaseId,
                        (Guid?)null),
                cancellationToken);

        EnsureOneRowUpdated(
            affectedRows,
            eventId,
            "schedule retry");
    }

    public async Task MarkNoLogsFoundAsync(
        Guid eventId,
        Guid leaseId,
        string? lastError,
        CancellationToken cancellationToken = default)
    {
        var now = DateTimeOffset.UtcNow;

        var affectedRows = await dbContext.IntegrationFailures
            .Where(x =>
                x.EventId == eventId &&
                x.InvestigationStatus == "Processing" &&
                x.LeaseId == leaseId)
            .ExecuteUpdateAsync(
                setters => setters
                    .SetProperty(
                        x => x.InvestigationStatus,
                        "NoLogsFound")
                    .SetProperty(
                        x => x.NextRetryAtUtc,
                        (DateTimeOffset?)null)
                    .SetProperty(
                        x => x.LastError,
                        lastError)
                    .SetProperty(
                        x => x.CompletedAtUtc,
                        now)
                    .SetProperty(
                        x => x.ProcessingLeaseExpiresAtUtc,
                        (DateTimeOffset?)null)
                    .SetProperty(
                        x => x.LeaseId,
                        (Guid?)null),
                cancellationToken);

        EnsureOneRowUpdated(
            affectedRows,
            eventId,
            "mark no logs found");
    }

    public async Task MarkFailedAsync(
        Guid eventId,
        Guid leaseId,
        string lastError,
        CancellationToken cancellationToken = default)
    {
        var now = DateTimeOffset.UtcNow;

        var affectedRows = await dbContext.IntegrationFailures
            .Where(x =>
                x.EventId == eventId &&
                x.InvestigationStatus == "Processing" &&
                x.LeaseId == leaseId)
            .ExecuteUpdateAsync(
                setters => setters
                    .SetProperty(
                        x => x.InvestigationStatus,
                        "Failed")
                    .SetProperty(
                        x => x.NextRetryAtUtc,
                        (DateTimeOffset?)null)
                    .SetProperty(
                        x => x.LastError,
                        lastError)
                    .SetProperty(
                        x => x.CompletedAtUtc,
                        now)
                    .SetProperty(
                        x => x.ProcessingLeaseExpiresAtUtc,
                        (DateTimeOffset?)null)
                    .SetProperty(
                        x => x.LeaseId,
                        (Guid?)null),
                cancellationToken);

        EnsureOneRowUpdated(
            affectedRows,
            eventId,
            "mark failed");
    }

    public async Task<bool> RenewLeaseAsync(
    Guid eventId,
    Guid leaseId,
    DateTimeOffset newLeaseExpiresAtUtc,
    CancellationToken cancellationToken = default)
    {
        var now = DateTimeOffset.UtcNow;

        if (newLeaseExpiresAtUtc <= now)
        {
            throw new ArgumentException(
                "New lease expiry must be in the future.",
                nameof(newLeaseExpiresAtUtc));
        }

        var affectedRows = await dbContext.IntegrationFailures
            .Where(x =>
                x.EventId == eventId &&
                x.InvestigationStatus == "Processing" &&
                x.LeaseId == leaseId &&
                x.ProcessingLeaseExpiresAtUtc != null &&
                x.ProcessingLeaseExpiresAtUtc > now)
            .ExecuteUpdateAsync(
                setters => setters.SetProperty(
                    x => x.ProcessingLeaseExpiresAtUtc,
                    newLeaseExpiresAtUtc),
                cancellationToken);

        return affectedRows == 1;
    }

    private static void EnsureOneRowUpdated(
        int affectedRows,
        Guid eventId,
        string operation)
    {
        if (affectedRows != 1)
        {
            throw new InvalidOperationException(
                $"Could not {operation} for EventId {eventId}. " +
                $"Expected one updated row, but found {affectedRows}. " +
                "The event may no longer be owned by this worker.");
        }
    }
}
