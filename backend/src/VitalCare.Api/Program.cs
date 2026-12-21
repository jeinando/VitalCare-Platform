using VitalCare.Modules.Identity.Infrastructure;
using VitalCare.Modules.Providers.Infrastructure;
using VitalCare.Shared.Infrastructure;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddOpenApi();
builder.Services.AddAuditLog(builder.Configuration);
builder.Services.AddIdentityModule(builder.Configuration);
builder.Services.AddProvidersModule(builder.Configuration);

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseHttpsRedirection();

app.MapGet("/health", () => Results.Ok(new { status = "healthy" }));
app.MapIdentityEndpoints();
app.MapProvidersEndpoints();

app.Run();

// Exposed so integration tests can start the API with WebApplicationFactory.
public partial class Program
{
}
