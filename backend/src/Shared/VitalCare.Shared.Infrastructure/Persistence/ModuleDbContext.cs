using System.Linq.Expressions;
using System.Reflection;
using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;
using VitalCare.Shared.Infrastructure.Auditing;
using VitalCare.Shared.Kernel;

namespace VitalCare.Shared.Infrastructure.Persistence;

/// <summary>
/// Base for every module's DbContext (ADR-008): the module's own schema, snake_case names, and the
/// application-level provider filter on business entities (ADR-002). Row-level security in the
/// database is the second line of defense.
/// </summary>
public abstract partial class ModuleDbContext : DbContext
{
    /// <summary>Entities with this property are business data of one provider.</summary>
    public const string ProviderIdProperty = "ProviderId";

    private readonly ITenantContext _tenantContext;

    protected ModuleDbContext(DbContextOptions options, ITenantContext tenantContext)
        : base(options)
    {
        _tenantContext = tenantContext;

        // Every SaveChanges runs in a transaction, where TenantCommandInterceptor sets the provider once.
        Database.AutoTransactionBehavior = AutoTransactionBehavior.Always;
    }

    protected abstract string Schema { get; }

    // Read per query: EF Core parameterizes members of the context instance, so the cached model is shared safely.
    private Guid? CurrentProviderId => _tenantContext.ProviderId;

    private static readonly PropertyInfo CurrentProviderIdMember =
        typeof(ModuleDbContext).GetProperty(nameof(CurrentProviderId), BindingFlags.Instance | BindingFlags.NonPublic)!;

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasDefaultSchema(Schema);
        modelBuilder.ApplyConfiguration(new AuditEntryConfiguration());
        modelBuilder.ApplyConfigurationsFromAssembly(GetType().Assembly);

        foreach (var entityType in modelBuilder.Model.GetEntityTypes())
        {
            UseSnakeCaseNames(entityType);
            if (entityType.BaseType is null && entityType.FindProperty(ProviderIdProperty) is not null)
            {
                entityType.SetQueryFilter(ProviderFilter(entityType.ClrType));
            }
        }
    }

    private LambdaExpression ProviderFilter(Type entityClrType)
    {
        var entity = Expression.Parameter(entityClrType, "entity");
        var rowProvider = Expression.Convert(Expression.Property(entity, ProviderIdProperty), typeof(Guid?));
        var currentProvider = Expression.Property(Expression.Constant(this, typeof(ModuleDbContext)), CurrentProviderIdMember);
        return Expression.Lambda(Expression.Equal(rowProvider, currentProvider), entity);
    }

    private static void UseSnakeCaseNames(IMutableEntityType entityType)
    {
        if (entityType.GetTableName() is { } table)
        {
            entityType.SetTableName(ToSnakeCase(table));
        }

        foreach (var property in entityType.GetProperties())
        {
            property.SetColumnName(ToSnakeCase(property.GetColumnName()));
        }
    }

    private static string ToSnakeCase(string name) => WordBoundary().Replace(name, "_$1").ToLowerInvariant();

    [GeneratedRegex("(?<=[a-z0-9])([A-Z])")]
    private static partial Regex WordBoundary();
}
