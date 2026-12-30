using System.Reflection;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;
using Npgsql;
using Testcontainers.PostgreSql;
using VitalCare.Shared.Infrastructure.Persistence;

namespace VitalCare.Shared.Infrastructure.IntegrationTests;

/// <summary>
/// A real PostgreSQL 17 with the same roles as the local and CI databases, and every module's
/// migrations applied by vitalcare_migrator, as the pipeline does.
/// </summary>
public sealed class PostgresFixture : IAsyncLifetime
{
    private const string MigratorPassword = "vitalcare_migrator_local_only";
    private const string AppPassword = "vitalcare_app_local_only";

    private readonly PostgreSqlContainer _container = new PostgreSqlBuilder("postgres:17").Build();

    public string SuperuserConnectionString => _container.GetConnectionString();

    public string MigratorConnectionString => As("vitalcare_migrator", MigratorPassword);

    public string AppConnectionString => As("vitalcare_app", AppPassword);

    public async Task InitializeAsync()
    {
        await _container.StartAsync();
        await ExecuteScriptAsync("roles.sql");
        await ExecuteScriptAsync("local-passwords.sql");
        await ApplyModuleMigrationsAsync();
        await ProbeDbContext.CreateTableAsync(MigratorConnectionString);
    }

    public Task DisposeAsync() => _container.DisposeAsync().AsTask();

    public static async Task ExecuteAsync(string connectionString, string sql)
    {
        await using var connection = new NpgsqlConnection(connectionString);
        await connection.OpenAsync();
        await using var command = new NpgsqlCommand(sql, connection);
        await command.ExecuteNonQueryAsync();
    }

    public static async Task<List<string>> QueryStringsAsync(string connectionString, string sql)
    {
        await using var connection = new NpgsqlConnection(connectionString);
        await connection.OpenAsync();
        await using var command = new NpgsqlCommand(sql, connection);
        await using var reader = await command.ExecuteReaderAsync();
        var values = new List<string>();
        while (await reader.ReadAsync())
        {
            values.Add(reader.GetString(0));
        }

        return values;
    }

    private string As(string username, string password) =>
        new NpgsqlConnectionStringBuilder(SuperuserConnectionString) { Username = username, Password = password }
            .ConnectionString;

    private async Task ExecuteScriptAsync(string fileName) =>
        await ExecuteAsync(
            SuperuserConnectionString,
            await File.ReadAllTextAsync(Path.Combine(AppContext.BaseDirectory, fileName)));

    /// <summary>Uses each module's design-time factory, the same configuration the migration scripts use.</summary>
    private async Task ApplyModuleMigrationsAsync()
    {
        foreach (var factoryType in ModuleDbContextFactories())
        {
            var factory = Activator.CreateInstance(factoryType, nonPublic: true)!;
            var createDbContext = factoryType.GetMethod("CreateDbContext")!;
            await using var context = (DbContext)createDbContext.Invoke(factory, [Array.Empty<string>()])!;
            context.Database.SetConnectionString(MigratorConnectionString);
            await context.Database.MigrateAsync();
        }
    }

    /// <summary>Every module, plus Shared.Infrastructure, which owns the audit schema (ADR-010).</summary>
    private static IEnumerable<Type> ModuleDbContextFactories() =>
        Directory.GetFiles(AppContext.BaseDirectory, "VitalCare.Modules.*.Infrastructure.dll")
            .Select(Assembly.LoadFrom)
            .Append(typeof(ModuleDbContext).Assembly)
            .SelectMany(assembly => assembly.GetTypes())
            .Where(type => !type.IsAbstract && type.GetInterfaces().Any(IsDesignTimeFactory));

    private static bool IsDesignTimeFactory(Type type) =>
        type.IsGenericType && type.GetGenericTypeDefinition() == typeof(IDesignTimeDbContextFactory<>);
}

[CollectionDefinition(Name)]
public sealed class PostgresTestGroup : ICollectionFixture<PostgresFixture>
{
    public const string Name = "PostgreSQL";
}
