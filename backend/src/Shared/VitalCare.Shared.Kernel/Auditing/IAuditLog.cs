namespace VitalCare.Shared.Kernel.Auditing;

/// <summary>Records reads of audited data. Changes need no call: they are recorded when saved.</summary>
public interface IAuditLog
{
    Task RecordReadAsync<TEntity>(Guid entityId, CancellationToken cancellationToken)
        where TEntity : IAudited;
}
