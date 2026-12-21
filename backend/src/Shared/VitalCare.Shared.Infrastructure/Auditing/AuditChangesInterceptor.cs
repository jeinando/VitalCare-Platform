using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using VitalCare.Shared.Kernel.Auditing;

namespace VitalCare.Shared.Infrastructure.Auditing;

/// <summary>
/// Adds an audit entry for every audited entity that is created, updated or deleted. The entries
/// are saved by the same SaveChanges, in its transaction: if the audit insert fails, the change
/// rolls back (ADR-010).
/// </summary>
public sealed class AuditChangesInterceptor(AuditEntryFactory auditEntryFactory) : SaveChangesInterceptor
{
    public override InterceptionResult<int> SavingChanges(DbContextEventData eventData, InterceptionResult<int> result)
    {
        AddAuditEntries(eventData.Context);
        return result;
    }

    public override ValueTask<InterceptionResult<int>> SavingChangesAsync(
        DbContextEventData eventData,
        InterceptionResult<int> result,
        CancellationToken cancellationToken = default)
    {
        AddAuditEntries(eventData.Context);
        return ValueTask.FromResult(result);
    }

    private void AddAuditEntries(DbContext? context)
    {
        if (context is null)
        {
            return;
        }

        var entries = context.ChangeTracker.Entries<IAudited>()
            .Where(entry => entry.State is EntityState.Added or EntityState.Modified or EntityState.Deleted)
            .Select(entry => auditEntryFactory.Create(ActionFor(entry.State), entry.Entity.GetType().Name, entry.Entity.Id))
            .ToList();

        context.AddRange(entries);
    }

    private static AuditAction ActionFor(EntityState state) => state switch
    {
        EntityState.Added => AuditAction.Create,
        EntityState.Modified => AuditAction.Update,
        _ => AuditAction.Delete,
    };
}
