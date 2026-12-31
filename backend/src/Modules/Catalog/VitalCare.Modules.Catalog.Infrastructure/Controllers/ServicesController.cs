using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VitalCare.Modules.Catalog.Application.Services.ListServices;
using VitalCare.Shared.Infrastructure.Http;
using VitalCare.Shared.Infrastructure.Tenancy;
using VitalCare.Shared.Kernel.Messaging;

namespace VitalCare.Modules.Catalog.Infrastructure.Controllers;

[ApiController]
[Route("catalog/services")]
[Produces("application/json")]
public sealed class ServicesController(
    IQueryHandler<ListServicesQuery, IReadOnlyList<ServiceSummary>> listServices) : ControllerBase
{
    [HttpGet]
    [AllowAnonymous]
    [PublicProviderData]
    public async Task<ActionResult<IReadOnlyList<ServiceResponse>>> List(CancellationToken cancellationToken)
    {
        var result = await listServices.HandleAsync(new ListServicesQuery(), cancellationToken);
        return result.IsSuccess ? Ok(result.Value.Select(ServiceResponse.From)) : result.Error.ToProblem();
    }
}

public sealed record ServiceResponse(Guid Id, string Name, string Description)
{
    public static ServiceResponse From(ServiceSummary service) =>
        new(service.Id, service.Name, service.Description);
}
