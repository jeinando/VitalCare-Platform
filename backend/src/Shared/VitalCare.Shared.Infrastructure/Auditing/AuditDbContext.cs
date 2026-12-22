using Microsoft.EntityFrameworkCore;
using VitalCare.Shared.Infrastructure.Persistence;
using VitalCare.Shared.Kernel;

namespace VitalCare.Shared.Infrastructure.Auditing;

/// <summary>Owns the audit schema and its migrations, and saves read entries (ADR-010).</summary>
public sealed class AuditDbContext(DbContextOptions<AuditDbContext> options, ITenantContext tenantContext)
    : ModuleDbContext(options, tenantContext)
{
    public const string SchemaName = "audit";

    public DbSet<AuditEntry> Entries => Set<AuditEntry>();

    protected override string Schema => SchemaName;

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        modelBuilder.Entity<AuditEntry>().ToTable(table => table.ExcludeFromMigrations(excluded: false));
    }
}
