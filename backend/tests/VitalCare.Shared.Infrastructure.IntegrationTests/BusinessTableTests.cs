namespace VitalCare.Shared.Infrastructure.IntegrationTests;

/// <summary>Every business table carries provider_id and forced row-level security (ADR-002, TEC-04).</summary>
[Collection(PostgresTestGroup.Name)]
public sealed class BusinessTableTests(PostgresFixture database)
{
    // Tables that are not business data of one provider. Adding one here needs a reason in review.
    private const string ExemptTables = """
        (n.nspname = 'providers' AND c.relname = 'providers')  /* the tenant registry itself */
        OR (n.nspname = 'identity' AND c.relname = 'accounts') /* a person's account, for every provider (ADR-011) */
        OR c.relname = '__ef_migrations_history'               /* migration bookkeeping */
        """;

    private const string NonCompliantTables = $"""
        SELECT n.nspname || '.' || c.relname
        FROM pg_class c
        JOIN pg_namespace n ON n.oid = c.relnamespace
        WHERE c.relkind IN ('r', 'p')
          AND n.nspname NOT IN ('pg_catalog', 'information_schema')
          AND n.nspname NOT LIKE 'pg\_%'
          AND NOT ({ExemptTables})
          AND (NOT c.relrowsecurity
               OR NOT c.relforcerowsecurity
               OR NOT EXISTS (SELECT 1 FROM pg_attribute a
                              WHERE a.attrelid = c.oid AND a.attname = 'provider_id' AND NOT a.attisdropped)
               OR NOT EXISTS (SELECT 1 FROM pg_policy p WHERE p.polrelid = c.oid))
        ORDER BY 1
        """;

    [Fact]
    public async Task Every_business_table_has_provider_id_and_forced_row_level_security()
    {
        var nonCompliant = await PostgresFixture.QueryStringsAsync(database.SuperuserConnectionString, NonCompliantTables);

        nonCompliant.ShouldBeEmpty();
    }

    [Fact]
    public async Task The_check_reports_a_table_without_provider_id()
    {
        await PostgresFixture.ExecuteAsync(
            database.MigratorConnectionString,
            "CREATE SCHEMA check_probe; CREATE TABLE check_probe.untenanted (id uuid PRIMARY KEY);");
        try
        {
            var nonCompliant = await PostgresFixture.QueryStringsAsync(database.SuperuserConnectionString, NonCompliantTables);

            nonCompliant.ShouldContain("check_probe.untenanted");
        }
        finally
        {
            await PostgresFixture.ExecuteAsync(database.MigratorConnectionString, "DROP SCHEMA check_probe CASCADE;");
        }
    }

    [Fact]
    public async Task Module_tables_belong_to_the_owner_role_and_the_app_role_cannot_bypass_rls()
    {
        var tableOwners = await PostgresFixture.QueryStringsAsync(
            database.SuperuserConnectionString,
            "SELECT DISTINCT tableowner FROM pg_tables WHERE schemaname NOT IN ('pg_catalog', 'information_schema')");
        var appRolePrivileges = await PostgresFixture.QueryStringsAsync(
            database.SuperuserConnectionString,
            "SELECT format('super=%s bypassrls=%s', rolsuper::text, rolbypassrls::text) FROM pg_roles WHERE rolname = 'vitalcare_app'");

        tableOwners.ShouldBe(["vitalcare_owner"]);
        appRolePrivileges.ShouldBe(["super=false bypassrls=false"]);
    }
}
