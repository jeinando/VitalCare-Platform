using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;
using VitalCare.Shared.Infrastructure;
using VitalCare.Shared.Infrastructure.Tenancy;

namespace VitalCare.Modules.Identity.Infrastructure.Persistence;

/// <summary>
/// Used only by the dotnet-ef tool to create migrations and their SQL scripts. It never connects:
/// infra/database/migrate.sh runs the scripts.
/// </summary>
internal sealed class IdentityDbContextFactory : IDesignTimeDbContextFactory<IdentityDbContext>
{
    public IdentityDbContext CreateDbContext(string[] args)
    {
        var options = new DbContextOptionsBuilder<IdentityDbContext>()
            .UseNpgsql(npgsql => npgsql.MigrationsHistoryTable(
                SharedInfrastructureModule.MigrationsHistoryTable, IdentityDbContext.SchemaName))
            .Options;
        return new IdentityDbContext(options, new NoTenantContext());
    }
}
