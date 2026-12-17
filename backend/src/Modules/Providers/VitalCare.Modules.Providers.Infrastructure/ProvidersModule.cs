using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using VitalCare.Modules.Providers.Infrastructure.Persistence;
using VitalCare.Shared.Infrastructure;

namespace VitalCare.Modules.Providers.Infrastructure;

public static class ProvidersModule
{
    public static IServiceCollection AddProvidersModule(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        return services.AddModuleDbContext<ProvidersDbContext>(configuration, ProvidersDbContext.SchemaName);
    }

    public static IEndpointRouteBuilder MapProvidersEndpoints(this IEndpointRouteBuilder endpoints)
    {
        return endpoints;
    }
}
