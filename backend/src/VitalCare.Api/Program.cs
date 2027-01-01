using VitalCare.Modules.Catalog.Infrastructure;
using VitalCare.Modules.Identity.Infrastructure;
using VitalCare.Modules.Providers.Infrastructure;
using VitalCare.Shared.Infrastructure;
using VitalCare.Shared.Infrastructure.Http;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddOpenApi();
builder.Services.AddControllers()
    .AddErrorProblemDetails()
    .AddApplicationPart(typeof(CatalogModule).Assembly)
    .AddApplicationPart(typeof(IdentityModule).Assembly)
    .AddApplicationPart(typeof(ProvidersModule).Assembly);
builder.Services.AddAuditLog(builder.Configuration);
builder.Services.AddCatalogModule(builder.Configuration);
builder.Services.AddIdentityModule(builder.Configuration);
builder.Services.AddProvidersModule(builder.Configuration);

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseHttpsRedirection();

app.UseRateLimiter();

app.MapHealth();
app.MapControllers();

app.Run();

// Exposed so integration tests can start the API with WebApplicationFactory.
public partial class Program
{
}
