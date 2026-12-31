using Microsoft.EntityFrameworkCore;
using VitalCare.Modules.Catalog.Domain;
using VitalCare.Shared.Infrastructure.Persistence;
using VitalCare.Shared.Kernel;

namespace VitalCare.Modules.Catalog.Infrastructure.Persistence;

public sealed class CatalogDbContext(DbContextOptions<CatalogDbContext> options, ITenantContext tenantContext)
    : ModuleDbContext(options, tenantContext)
{
    public const string SchemaName = "catalog";

    public DbSet<CareService> Services => Set<CareService>();

    protected override string Schema => SchemaName;
}
