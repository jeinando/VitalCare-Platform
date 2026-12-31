using System.Net.Http.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using VitalCare.Modules.Catalog.Infrastructure.Controllers;
using VitalCare.Shared.Infrastructure.IntegrationTests;

namespace VitalCare.Modules.Catalog.IntegrationTests;

/// <summary>HU-009, through the real API and a real database: no session, as a visitor of the portal.</summary>
public sealed class ListServicesTests(PostgresFixture database) : IClassFixture<PostgresFixture>
{
    [Fact]
    public async Task A_visitor_sees_the_services_with_their_description()
    {
        var services = await GetServicesAsync();

        services.Select(service => service.Name).ShouldBe(
        [
            "Apoyo en Actividades Diarias",
            "Asistencia Médica Básica",
            "Compañía y Acompañamiento",
            "Cuidado a Domicilio",
        ]);
        services.ShouldAllBe(service => service.Description.Length > 0);
    }

    [Fact]
    public async Task A_visitor_does_not_see_the_services_of_another_provider()
    {
        // The superuser bypasses row-level security, so it can insert a row of any provider.
        await PostgresFixture.ExecuteAsync(
            database.SuperuserConnectionString,
            """
            INSERT INTO catalog.services (id, provider_id, name, description)
            VALUES (gen_random_uuid(), gen_random_uuid(), 'Other provider', 'Not VitalCare')
            """);

        var services = await GetServicesAsync();

        services.ShouldNotContain(service => service.Name == "Other provider");
    }

    private async Task<List<ServiceResponse>> GetServicesAsync()
    {
        await using var api = new WebApplicationFactory<Program>().WithWebHostBuilder(host =>
            host.UseSetting("ConnectionStrings:VitalCare", database.AppConnectionString));
        using var client = api.CreateClient();
        return (await client.GetFromJsonAsync<List<ServiceResponse>>(new Uri("/catalog/services", UriKind.Relative)))!;
    }
}
