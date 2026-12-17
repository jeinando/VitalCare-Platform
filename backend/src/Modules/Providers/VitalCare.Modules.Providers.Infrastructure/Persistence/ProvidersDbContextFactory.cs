using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;
using VitalCare.Shared.Infrastructure;
using VitalCare.Shared.Infrastructure.Tenancy;

namespace VitalCare.Modules.Providers.Infrastructure.Persistence;

/// <summary>
/// Used only by the dotnet-ef tool to create migrations and bundles. It never connects:
/// the bundle receives the real connection string with --connection.
/// </summary>
internal sealed class ProvidersDbContextFactory : IDesignTimeDbContextFactory<ProvidersDbContext>
{
    public ProvidersDbContext CreateDbContext(string[] args)
    {
        var options = new DbContextOptionsBuilder<ProvidersDbContext>()
            .UseNpgsql(npgsql => npgsql.MigrationsHistoryTable(
                SharedInfrastructureModule.MigrationsHistoryTable, ProvidersDbContext.SchemaName))
            .Options;
        return new ProvidersDbContext(options, new NoTenantContext());
    }
}
