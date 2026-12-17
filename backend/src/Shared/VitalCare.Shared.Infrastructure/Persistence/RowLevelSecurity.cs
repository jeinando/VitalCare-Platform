using Microsoft.EntityFrameworkCore.Migrations;

namespace VitalCare.Shared.Infrastructure.Persistence;

/// <summary>
/// Row-level security for business tables (ADR-002, ADR-009). Every migration that creates a
/// business table calls <see cref="EnableProviderIsolation"/> for it.
/// </summary>
public static class RowLevelSecurity
{
    public const string ProviderSetting = "app.provider_id";

    public const string ProviderColumn = "provider_id";

    private const string PolicyName = "provider_isolation";

    // An unset or reset setting reads as an empty string, which matches no row.
    private const string CurrentProvider = $"NULLIF(current_setting('{ProviderSetting}', true), '')::uuid";

    public static void EnableProviderIsolation(this MigrationBuilder migrationBuilder, string schema, string table) =>
        migrationBuilder.Sql(ProviderIsolationSql(schema, table));

    /// <summary>FORCE makes the policy apply to the table owner too, not only to the application role.</summary>
    public static string ProviderIsolationSql(string schema, string table) =>
        $"""
        ALTER TABLE "{schema}"."{table}" ENABLE ROW LEVEL SECURITY;
        ALTER TABLE "{schema}"."{table}" FORCE ROW LEVEL SECURITY;
        CREATE POLICY {PolicyName} ON "{schema}"."{table}"
            USING ({ProviderColumn} = {CurrentProvider})
            WITH CHECK ({ProviderColumn} = {CurrentProvider});
        """;
}
