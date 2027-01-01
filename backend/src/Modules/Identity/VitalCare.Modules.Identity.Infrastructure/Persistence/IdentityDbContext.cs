using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using VitalCare.Shared.Infrastructure.Persistence;
using VitalCare.Shared.Kernel;

namespace VitalCare.Modules.Identity.Infrastructure.Persistence;

public sealed class IdentityDbContext(DbContextOptions<IdentityDbContext> options, ITenantContext tenantContext)
    : ModuleDbContext(options, tenantContext)
{
    public const string SchemaName = "identity";

    public DbSet<IdentityUser<Guid>> Accounts => Set<IdentityUser<Guid>>();

    protected override string Schema => SchemaName;
}
