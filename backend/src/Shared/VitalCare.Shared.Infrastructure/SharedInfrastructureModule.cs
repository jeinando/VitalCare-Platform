using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using VitalCare.Shared.Infrastructure.Auditing;
using VitalCare.Shared.Infrastructure.Persistence;
using VitalCare.Shared.Infrastructure.Tenancy;
using VitalCare.Shared.Kernel;
using VitalCare.Shared.Kernel.Auditing;

namespace VitalCare.Shared.Infrastructure;

public static class SharedInfrastructureModule
{
    /// <summary>The application connects with the vitalcare_app role, which row-level security applies to.</summary>
    public const string ConnectionStringName = "VitalCare";

    public const string MigrationsHistoryTable = "__ef_migrations_history";

    /// <summary>Registers the audit log (ADR-010): read entries through <see cref="IAuditLog"/>.</summary>
    public static IServiceCollection AddAuditLog(this IServiceCollection services, IConfiguration configuration)
    {
        services.TryAddScoped<IAuditLog, AuditLog>();
        return services.AddModuleDbContext<AuditDbContext>(configuration, AuditDbContext.SchemaName);
    }

    /// <summary>Registers a module's DbContext on PostgreSQL, scoped to the current provider and audited.</summary>
    public static IServiceCollection AddModuleDbContext<TContext>(
        this IServiceCollection services,
        IConfiguration configuration,
        string schema)
        where TContext : ModuleDbContext
    {
        services.AddHttpContextAccessor();
        services.TryAddSingleton(TimeProvider.System);
        services.TryAddScoped<ITenantContext, RequestTenantContext>();
        services.TryAddScoped<TenantCommandInterceptor>();
        services.TryAddScoped<AuditEntryFactory>();
        services.TryAddScoped<AuditChangesInterceptor>();

        var connectionString = configuration.GetConnectionString(ConnectionStringName);
        return services.AddDbContext<TContext>((provider, options) => options
            .UseNpgsql(connectionString, npgsql => npgsql.MigrationsHistoryTable(MigrationsHistoryTable, schema))
            .AddInterceptors(
                provider.GetRequiredService<TenantCommandInterceptor>(),
                provider.GetRequiredService<AuditChangesInterceptor>()));
    }
}
