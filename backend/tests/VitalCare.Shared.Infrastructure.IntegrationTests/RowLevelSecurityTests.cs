using Microsoft.EntityFrameworkCore;
using Npgsql;
using VitalCare.Shared.Infrastructure.Auditing;
using VitalCare.Shared.Infrastructure.Persistence;
using VitalCare.Shared.Kernel;
using VitalCare.Shared.Kernel.Auditing;

namespace VitalCare.Shared.Infrastructure.IntegrationTests;

/// <summary>
/// Provider isolation through the shared plumbing (interceptor, policy, roles), on a probe table:
/// no module has business tables yet.
/// </summary>
[Collection(PostgresTestGroup.Name)]
public sealed class RowLevelSecurityTests(PostgresFixture database) : IAsyncLifetime
{
    private const string InsufficientPrivilege = "42501";

    private readonly Guid _providerA = Guid.NewGuid();
    private readonly Guid _providerB = Guid.NewGuid();

    public async Task InitializeAsync()
    {
        await AddNoteAsync(_providerA, "note of A");
        await AddNoteAsync(_providerB, "note of B");
    }

    public Task DisposeAsync() => Task.CompletedTask;

    [Fact]
    public async Task A_provider_sees_only_its_own_rows_even_without_the_application_filter()
    {
        await using var context = ProbeDbContext.Create(database.AppConnectionString, _providerA);

        var notes = await context.Notes.IgnoreQueryFilters().Select(note => note.ProviderId).ToListAsync();

        notes.ShouldAllBe(providerId => providerId == _providerA);
        notes.ShouldNotBeEmpty();
    }

    [Fact]
    public async Task The_application_filter_isolates_providers_even_on_a_connection_that_bypasses_rls()
    {
        await using var context = ProbeDbContext.Create(database.SuperuserConnectionString, _providerA);

        var notes = await context.Notes.Select(note => note.ProviderId).ToListAsync();

        notes.ShouldAllBe(providerId => providerId == _providerA);
        notes.ShouldNotBeEmpty();
    }

    [Fact]
    public async Task A_provider_cannot_write_rows_for_another_provider()
    {
        await using var context = ProbeDbContext.Create(database.AppConnectionString, _providerA);
        context.Notes.Add(new Note { Id = Guid.NewGuid(), ProviderId = _providerB, Text = "forged" });

        var error = await Should.ThrowAsync<DbUpdateException>(() => context.SaveChangesAsync());

        error.InnerException.ShouldBeOfType<PostgresException>().SqlState.ShouldBe(InsufficientPrivilege);
    }

    [Fact]
    public async Task Without_a_provider_no_rows_are_visible_even_on_a_reused_pooled_connection()
    {
        await using (var previousRequest = ProbeDbContext.Create(database.AppConnectionString, _providerA))
        {
            (await previousRequest.Notes.IgnoreQueryFilters().CountAsync()).ShouldBeGreaterThan(0);
        }

        await using var context = ProbeDbContext.Create(database.AppConnectionString, providerId: null);

        (await context.Notes.IgnoreQueryFilters().CountAsync()).ShouldBe(0);
    }

    private async Task AddNoteAsync(Guid providerId, string text)
    {
        await using var context = ProbeDbContext.Create(database.AppConnectionString, providerId);
        context.Notes.Add(new Note { Id = Guid.NewGuid(), ProviderId = providerId, Text = text });
        await context.SaveChangesAsync();
    }

}

public sealed class Note
{
    public required Guid Id { get; init; }

    public required Guid ProviderId { get; init; }

    public required string Text { get; init; }
}

/// <summary>Stands in for patient or payment data, whose changes are audited.</summary>
public sealed class CareRecord : IAudited
{
    public required Guid Id { get; init; }

    public required Guid ProviderId { get; init; }

    public required string Text { get; set; }
}

public sealed class ProbeDbContext(DbContextOptions<ProbeDbContext> options, ITenantContext tenantContext)
    : ModuleDbContext(options, tenantContext)
{
    public const string SchemaName = "rls_probe";

    public DbSet<Note> Notes => Set<Note>();

    public DbSet<CareRecord> CareRecords => Set<CareRecord>();

    protected override string Schema => SchemaName;

    /// <summary>With an audit entry factory, changes to <see cref="CareRecord"/> are audited as in the API.</summary>
    public static ProbeDbContext Create(string connectionString, Guid? providerId, AuditEntryFactory? audit = null)
    {
        var tenant = new FixedTenantContext(providerId);
        var options = new DbContextOptionsBuilder<ProbeDbContext>()
            .UseNpgsql(connectionString)
            .AddInterceptors(new TenantCommandInterceptor(tenant));
        if (audit is not null)
        {
            options.AddInterceptors(new AuditChangesInterceptor(audit));
        }

        return new ProbeDbContext(options.Options, tenant);
    }

    /// <summary>Creates the probe table the way a module migration creates a business table.</summary>
    public static async Task CreateTableAsync(string migratorConnectionString)
    {
        await using var context = Create(migratorConnectionString, providerId: null);
        var sql = context.Database.GenerateCreateScript()
            + RowLevelSecurity.ProviderIsolationSql(SchemaName, "notes")
            + RowLevelSecurity.ProviderIsolationSql(SchemaName, "care_records");
        await PostgresFixture.ExecuteAsync(migratorConnectionString, sql);
    }
}

public sealed record FixedTenantContext(Guid? ProviderId) : ITenantContext;
