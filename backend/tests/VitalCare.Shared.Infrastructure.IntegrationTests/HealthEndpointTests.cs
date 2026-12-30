using System.Net;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Npgsql;
using VitalCare.Shared.Infrastructure.Http;

namespace VitalCare.Shared.Infrastructure.IntegrationTests;

[Collection(PostgresTestGroup.Name)]
public sealed class HealthEndpointTests(PostgresFixture postgres)
{
    [Fact]
    public async Task Is_healthy_when_the_application_role_can_log_in()
    {
        var (status, body) = await GetHealthAsync(postgres.AppConnectionString);

        status.ShouldBe(HttpStatusCode.OK);
        body.ShouldBe("""{"status":"healthy"}""");
    }

    [Fact]
    public async Task Is_unhealthy_without_details_when_the_password_is_wrong()
    {
        var wrongPassword = new NpgsqlConnectionStringBuilder(postgres.AppConnectionString) { Password = "wrong" };

        var (status, body) = await GetHealthAsync(wrongPassword.ConnectionString);

        status.ShouldBe(HttpStatusCode.ServiceUnavailable);
        body.ShouldBe("""{"status":"unhealthy"}""");
    }

    [Fact]
    public async Task Is_unhealthy_when_the_database_is_not_configured()
    {
        var (status, _) = await GetHealthAsync(connectionString: null);

        status.ShouldBe(HttpStatusCode.ServiceUnavailable);
    }

    private static async Task<(HttpStatusCode Status, string Body)> GetHealthAsync(string? connectionString)
    {
        var builder = WebApplication.CreateBuilder();
        builder.WebHost.UseUrls("http://127.0.0.1:0");
        builder.Configuration[$"ConnectionStrings:{SharedInfrastructureModule.ConnectionStringName}"] = connectionString;
        builder.Services.AddAuditLog(builder.Configuration);
        await using var app = builder.Build();
        app.MapHealth();
        await app.StartAsync();

        using var client = new HttpClient();
        var response = await client.GetAsync(new Uri($"{app.Urls.Single()}/health"));
        return (response.StatusCode, await response.Content.ReadAsStringAsync());
    }
}
