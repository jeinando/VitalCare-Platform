using System.Net;
using System.Security.Claims;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using VitalCare.Shared.Infrastructure.Auditing;
using VitalCare.Shared.Infrastructure.Persistence;

namespace VitalCare.Shared.Infrastructure.IntegrationTests;

/// <summary>The audit log of patient and payment data (TEC-05, ADR-010).</summary>
[Collection(PostgresTestGroup.Name)]
public sealed class AuditLogTests(PostgresFixture database)
{
    private const string InsufficientPrivilege = "42501";
    private const string UserId = "user-1";

    private static readonly DateTimeOffset Now = new(2026, 12, 21, 15, 0, 0, TimeSpan.Zero);
    private static readonly IPAddress ClientIp = IPAddress.Parse("203.0.113.7");

    private readonly Guid _providerId = Guid.NewGuid();

    [Fact]
    public async Task Creating_audited_data_records_user_action_entity_date_and_origin()
    {
        var record = await CreateRecordAsync();

        var entry = (await EntriesForAsync(record.Id)).ShouldHaveSingleItem();

        entry.ShouldSatisfyAllConditions(
            () => entry.ProviderId.ShouldBe(_providerId),
            () => entry.UserId.ShouldBe(UserId),
            () => entry.Action.ShouldBe(AuditAction.Create),
            () => entry.EntityType.ShouldBe(nameof(CareRecord)),
            () => entry.OccurredAt.ShouldBe(Now),
            () => entry.IpAddress.ShouldBe(ClientIp),
            () => entry.ClientApp.ShouldBe("portal"));
    }

    [Fact]
    public async Task Updates_and_deletes_are_recorded()
    {
        var record = await CreateRecordAsync();
        await using (var context = ProbeDbContext.Create(database.AppConnectionString, _providerId, AuditEntries()))
        {
            var saved = await context.CareRecords.SingleAsync(row => row.Id == record.Id);
            saved.Text = "updated";
            await context.SaveChangesAsync();
            context.CareRecords.Remove(saved);
            await context.SaveChangesAsync();
        }

        var actions = (await EntriesForAsync(record.Id)).Select(entry => entry.Action);

        actions.ShouldBe([AuditAction.Create, AuditAction.Update, AuditAction.Delete], ignoreOrder: true);
    }

    [Fact]
    public async Task A_change_rolls_back_when_its_audit_entry_cannot_be_saved()
    {
        var userIdTooLongForTheLog = new string('x', 101);
        var record = NewRecord();
        await using (var context = ProbeDbContext.Create(
            database.AppConnectionString, _providerId, AuditEntries(userIdTooLongForTheLog)))
        {
            context.CareRecords.Add(record);
            await Should.ThrowAsync<DbUpdateException>(() => context.SaveChangesAsync());
        }

        (await RecordExistsAsync(record.Id)).ShouldBeFalse();
    }

    [Fact]
    public async Task A_change_without_an_authenticated_user_is_refused()
    {
        var record = NewRecord();
        await using (var context = ProbeDbContext.Create(database.AppConnectionString, _providerId, AuditEntries(userId: null)))
        {
            context.CareRecords.Add(record);
            await Should.ThrowAsync<InvalidOperationException>(() => context.SaveChangesAsync());
        }

        (await RecordExistsAsync(record.Id)).ShouldBeFalse();
    }

    [Fact]
    public async Task Reads_are_recorded()
    {
        var recordId = Guid.NewGuid();
        await using var context = CreateAuditDbContext();

        await new AuditLog(context, AuditEntries()).RecordReadAsync<CareRecord>(recordId, CancellationToken.None);

        (await EntriesForAsync(recordId)).ShouldHaveSingleItem().Action.ShouldBe(AuditAction.Read);
    }

    [Theory]
    [InlineData("UPDATE audit.audit_log SET user_id = 'someone else'")]
    [InlineData("DELETE FROM audit.audit_log")]
    [InlineData("TRUNCATE audit.audit_log")]
    public async Task The_application_cannot_change_or_delete_audit_entries(string sql)
    {
        var error = await Should.ThrowAsync<PostgresException>(
            () => PostgresFixture.ExecuteAsync(database.AppConnectionString, sql));

        error.SqlState.ShouldBe(InsufficientPrivilege);
    }

    [Fact]
    public void An_unknown_client_app_is_stored_as_unknown()
    {
        var entry = AuditEntries(clientApp: "forged-app").Create(AuditAction.Read, nameof(CareRecord), Guid.NewGuid());

        entry.ClientApp.ShouldBe(AuditEntryFactory.UnknownClientApp);
    }

    private AuditEntryFactory AuditEntries(string? userId = UserId, string clientApp = "portal")
    {
        var httpContext = new DefaultHttpContext();
        if (userId is not null)
        {
            httpContext.User = new ClaimsPrincipal(new ClaimsIdentity([new Claim(ClaimTypes.NameIdentifier, userId)], "test"));
        }

        httpContext.Connection.RemoteIpAddress = ClientIp;
        httpContext.Request.Headers[AuditEntryFactory.ClientAppHeader] = clientApp;

        return new AuditEntryFactory(
            new HttpContextAccessor { HttpContext = httpContext },
            new FixedTenantContext(_providerId),
            new FixedTimeProvider(Now));
    }

    private CareRecord NewRecord() => new() { Id = Guid.NewGuid(), ProviderId = _providerId, Text = "synthetic" };

    private async Task<CareRecord> CreateRecordAsync()
    {
        var record = NewRecord();
        await using var context = ProbeDbContext.Create(database.AppConnectionString, _providerId, AuditEntries());
        context.CareRecords.Add(record);
        await context.SaveChangesAsync();
        return record;
    }

    private async Task<bool> RecordExistsAsync(Guid recordId)
    {
        await using var context = ProbeDbContext.Create(database.AppConnectionString, _providerId);
        return await context.CareRecords.AnyAsync(row => row.Id == recordId);
    }

    private async Task<List<AuditEntry>> EntriesForAsync(Guid entityId)
    {
        await using var context = CreateAuditDbContext();
        return await context.Entries.Where(entry => entry.EntityId == entityId).ToListAsync();
    }

    private AuditDbContext CreateAuditDbContext()
    {
        var tenant = new FixedTenantContext(_providerId);
        var options = new DbContextOptionsBuilder<AuditDbContext>()
            .UseNpgsql(database.AppConnectionString)
            .AddInterceptors(new TenantCommandInterceptor(tenant))
            .Options;
        return new AuditDbContext(options, tenant);
    }

    private sealed class FixedTimeProvider(DateTimeOffset now) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => now;
    }
}
