namespace VitalCare.Modules.Catalog.Application.Services.ListServices;

public sealed record ListServicesQuery;

public sealed record ServiceSummary(Guid Id, string Name, string Description);
