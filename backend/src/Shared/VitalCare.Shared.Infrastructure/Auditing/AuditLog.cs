using VitalCare.Shared.Kernel.Auditing;

namespace VitalCare.Shared.Infrastructure.Auditing;

/// <summary>Saves a read entry before the data is returned, so a failed insert fails the read.</summary>
public sealed class AuditLog(AuditDbContext context, AuditEntryFactory auditEntryFactory) : IAuditLog
{
    public async Task RecordReadAsync<TEntity>(Guid entityId, CancellationToken cancellationToken)
        where TEntity : IAudited
    {
        context.Entries.Add(auditEntryFactory.Create(AuditAction.Read, typeof(TEntity).Name, entityId));
        await context.SaveChangesAsync(cancellationToken);
    }
}
