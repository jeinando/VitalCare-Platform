using System.Threading.RateLimiting;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.Extensions.DependencyInjection;

namespace VitalCare.Modules.Identity.Infrastructure;

/// <summary>Limits how often one IP address can use the account endpoints (ADR-011).</summary>
public static class AccountRateLimit
{
    public const string PolicyName = "accounts";

    public const int RequestsPerWindow = 10;

    private static readonly TimeSpan Window = TimeSpan.FromMinutes(10);

    // ponytail: counted in memory, per API instance; move to a shared store when the API runs on more than one.
    public static IServiceCollection AddAccountRateLimit(this IServiceCollection services) =>
        services.AddRateLimiter(options =>
        {
            options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
            options.AddPolicy(PolicyName, context => RateLimitPartition.GetFixedWindowLimiter(
                context.Connection.RemoteIpAddress?.ToString() ?? string.Empty,
                _ => new FixedWindowRateLimiterOptions { PermitLimit = RequestsPerWindow, Window = Window }));
        });
}
