using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using VitalCare.Shared.Infrastructure.Auditing;

namespace VitalCare.Shared.Infrastructure.Http;

/// <summary>
/// Anonymous, for the deployment pipeline. Healthy means the API can log in to its database and query it.
/// The response never says why it cannot: the reason is only in the logs.
/// </summary>
public static partial class HealthEndpoint
{
    public static void MapHealth(this IEndpointRouteBuilder endpoints) =>
        endpoints.MapGet("/health", CheckAsync).AllowAnonymous();

    private static async Task<IResult> CheckAsync(
        AuditDbContext database,
        ILoggerFactory loggerFactory,
        CancellationToken cancellationToken)
    {
        try
        {
            // Not CanConnectAsync: it hides the reason of a failure.
            await database.Database.ExecuteSqlAsync($"SELECT 1", cancellationToken);
            return Results.Ok(new { status = "healthy" });
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            LogDatabaseUnavailable(loggerFactory.CreateLogger(typeof(HealthEndpoint)), exception);
            return Results.Json(new { status = "unhealthy" }, statusCode: StatusCodes.Status503ServiceUnavailable);
        }
    }

    [LoggerMessage(Level = LogLevel.Error, Message = "The health check could not query the database.")]
    private static partial void LogDatabaseUnavailable(ILogger logger, Exception exception);
}
