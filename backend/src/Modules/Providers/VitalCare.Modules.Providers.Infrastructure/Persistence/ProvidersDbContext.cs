using Microsoft.EntityFrameworkCore;
using VitalCare.Modules.Providers.Domain;
using VitalCare.Shared.Infrastructure.Persistence;
using VitalCare.Shared.Kernel;

namespace VitalCare.Modules.Providers.Infrastructure.Persistence;

public sealed class ProvidersDbContext(DbContextOptions<ProvidersDbContext> options, ITenantContext tenantContext)
    : ModuleDbContext(options, tenantContext)
{
    public const string SchemaName = "providers";

    public DbSet<Provider> Providers => Set<Provider>();

    protected override string Schema => SchemaName;
}
