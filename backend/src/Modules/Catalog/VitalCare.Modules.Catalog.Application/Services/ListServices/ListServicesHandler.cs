using VitalCare.Modules.Catalog.Domain;
using VitalCare.Shared.Kernel;
using VitalCare.Shared.Kernel.Messaging;

namespace VitalCare.Modules.Catalog.Application.Services.ListServices;

public sealed class ListServicesHandler(ICareServiceRepository services)
    : IQueryHandler<ListServicesQuery, IReadOnlyList<ServiceSummary>>
{
    public async Task<Result<IReadOnlyList<ServiceSummary>>> HandleAsync(
        ListServicesQuery query, CancellationToken cancellationToken)
    {
        var found = await services.ListAsync(cancellationToken);
        return Result.Success<IReadOnlyList<ServiceSummary>>(
            [.. found.Select(service => new ServiceSummary(service.Id, service.Name, service.Description))]);
    }
}
