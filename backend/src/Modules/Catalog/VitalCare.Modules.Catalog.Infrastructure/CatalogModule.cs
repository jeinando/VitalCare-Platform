using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using VitalCare.Modules.Catalog.Application.Services.ListServices;
using VitalCare.Modules.Catalog.Domain;
using VitalCare.Modules.Catalog.Infrastructure.Persistence;
using VitalCare.Shared.Infrastructure;
using VitalCare.Shared.Kernel.Messaging;

namespace VitalCare.Modules.Catalog.Infrastructure;

public static class CatalogModule
{
    public static IServiceCollection AddCatalogModule(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        services.AddScoped<ICareServiceRepository, CareServiceRepository>();
        services.AddScoped<IQueryHandler<ListServicesQuery, IReadOnlyList<ServiceSummary>>, ListServicesHandler>();
        return services.AddModuleDbContext<CatalogDbContext>(configuration, CatalogDbContext.SchemaName);
    }
}
