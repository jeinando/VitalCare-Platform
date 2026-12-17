using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using VitalCare.Shared.Infrastructure.Persistence;
using VitalCare.Shared.Infrastructure.Tenancy;
using VitalCare.Shared.Kernel;

namespace VitalCare.Shared.Infrastructure;

public static class SharedInfrastructureModule
{
    /// <summary>The application connects with the vitalcare_app role, which row-level security applies to.</summary>
    public const string ConnectionStringName = "VitalCare";

    public const string MigrationsHistoryTable = "__ef_migrations_history";

    /// <summary>Registers a module's DbContext on PostgreSQL, scoped to the current provider.</summary>
    public static IServiceCollection AddModuleDbContext<TContext>(
        this IServiceCollection services,
        IConfiguration configuration,
        string schema)
        where TContext : ModuleDbContext
    {
        services.TryAddScoped<ITenantContext, NoTenantContext>();
        services.TryAddScoped<TenantCommandInterceptor>();

        var connectionString = configuration.GetConnectionString(ConnectionStringName);
        return services.AddDbContext<TContext>((provider, options) => options
            .UseNpgsql(connectionString, npgsql => npgsql.MigrationsHistoryTable(MigrationsHistoryTable, schema))
            .AddInterceptors(provider.GetRequiredService<TenantCommandInterceptor>()));
    }
}
