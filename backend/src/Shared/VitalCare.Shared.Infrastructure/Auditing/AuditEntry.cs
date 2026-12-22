using System.Net;

namespace VitalCare.Shared.Infrastructure.Auditing;

public enum AuditAction
{
    Read,
    Create,
    Update,
    Delete,
}

/// <summary>One row of audit.audit_log (ADR-010). Rows are only inserted, never changed.</summary>
public sealed class AuditEntry
{
    public required Guid Id { get; init; }

    public required Guid ProviderId { get; init; }

    public required DateTimeOffset OccurredAt { get; init; }

    public required string UserId { get; init; }

    public required AuditAction Action { get; init; }

    public required string EntityType { get; init; }

    public required Guid EntityId { get; init; }

    public required IPAddress? IpAddress { get; init; }

    public required string ClientApp { get; init; }
}
