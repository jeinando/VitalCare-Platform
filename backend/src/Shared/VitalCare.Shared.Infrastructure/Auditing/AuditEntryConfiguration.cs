using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace VitalCare.Shared.Infrastructure.Auditing;

/// <summary>
/// Every module's DbContext maps audit.audit_log so audit entries are saved in the module's own
/// transaction. Only <see cref="AuditDbContext"/> creates the table in its migrations.
/// </summary>
internal sealed class AuditEntryConfiguration : IEntityTypeConfiguration<AuditEntry>
{
    public const string Table = "audit_log";

    private const int UserIdMaxLength = 100;
    private const int ActionMaxLength = 10;
    private const int EntityTypeMaxLength = 100;
    private const int ClientAppMaxLength = 20;

    public void Configure(EntityTypeBuilder<AuditEntry> builder)
    {
        builder.ToTable(Table, AuditDbContext.SchemaName, table => table.ExcludeFromMigrations());
        builder.HasKey(entry => entry.Id);
        builder.Property(entry => entry.Id).ValueGeneratedNever();
        builder.Property(entry => entry.UserId).HasMaxLength(UserIdMaxLength);
        builder.Property(entry => entry.Action).HasConversion<string>().HasMaxLength(ActionMaxLength);
        builder.Property(entry => entry.EntityType).HasMaxLength(EntityTypeMaxLength);
        builder.Property(entry => entry.ClientApp).HasMaxLength(ClientAppMaxLength);
    }
}
