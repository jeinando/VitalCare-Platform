using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;
using VitalCare.Shared.Infrastructure.Tenancy;

namespace VitalCare.Shared.Infrastructure.Auditing;

/// <summary>
/// Used only by the dotnet-ef tool to create migrations and their SQL scripts. It never connects:
/// infra/database/migrate.sh runs the scripts.
/// </summary>
internal sealed class AuditDbContextFactory : IDesignTimeDbContextFactory<AuditDbContext>
{
    public AuditDbContext CreateDbContext(string[] args)
    {
        var options = new DbContextOptionsBuilder<AuditDbContext>()
            .UseNpgsql(npgsql => npgsql.MigrationsHistoryTable(
                SharedInfrastructureModule.MigrationsHistoryTable, AuditDbContext.SchemaName))
            .Options;
        return new AuditDbContext(options, new NoTenantContext());
    }
}
