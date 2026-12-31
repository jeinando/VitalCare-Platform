using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;
using VitalCare.Shared.Infrastructure;
using VitalCare.Shared.Infrastructure.Tenancy;

namespace VitalCare.Modules.Catalog.Infrastructure.Persistence;

/// <summary>
/// Used only by the dotnet-ef tool to create migrations and their SQL scripts. It never connects:
/// infra/database/migrate.sh runs the scripts.
/// </summary>
internal sealed class CatalogDbContextFactory : IDesignTimeDbContextFactory<CatalogDbContext>
{
    public CatalogDbContext CreateDbContext(string[] args)
    {
        var options = new DbContextOptionsBuilder<CatalogDbContext>()
            .UseNpgsql(npgsql => npgsql.MigrationsHistoryTable(
                SharedInfrastructureModule.MigrationsHistoryTable, CatalogDbContext.SchemaName))
            .Options;
        return new CatalogDbContext(options, new NoTenantContext());
    }
}
