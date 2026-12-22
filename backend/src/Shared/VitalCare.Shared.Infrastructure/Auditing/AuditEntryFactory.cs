using System.Security.Claims;
using Microsoft.AspNetCore.Http;
using VitalCare.Shared.Kernel;

namespace VitalCare.Shared.Infrastructure.Auditing;

/// <summary>
/// Builds audit entries from the current request: user, provider, time, IP address and client app.
/// Audited data is never served without a user and a provider, so a missing one is a bug and throws:
/// the change or read fails instead of going unrecorded.
/// </summary>
public sealed class AuditEntryFactory(
    IHttpContextAccessor httpContextAccessor,
    ITenantContext tenantContext,
    TimeProvider timeProvider)
{
    /// <summary>Sent by each client so entries show which app made the request.</summary>
    public const string ClientAppHeader = "X-Client-App";

    public const string UnknownClientApp = "unknown";

    // The header is set by the client, so only known values are stored.
    private static readonly HashSet<string> KnownClientApps = ["portal", "admin", "client-app", "caregiver-app"];

    public AuditEntry Create(AuditAction action, string entityType, Guid entityId)
    {
        var httpContext = httpContextAccessor.HttpContext
            ?? throw new InvalidOperationException("Audited data was accessed outside an HTTP request.");

        return new AuditEntry
        {
            Id = Guid.CreateVersion7(),
            ProviderId = tenantContext.ProviderId
                ?? throw new InvalidOperationException("Audited data was accessed without a provider."),
            OccurredAt = timeProvider.GetUtcNow(),
            UserId = httpContext.User.FindFirstValue(ClaimTypes.NameIdentifier)
                ?? throw new InvalidOperationException("Audited data was accessed without an authenticated user."),
            Action = action,
            EntityType = entityType,
            EntityId = entityId,
            IpAddress = httpContext.Connection.RemoteIpAddress,
            ClientApp = ClientAppOf(httpContext.Request),
        };
    }

    private static string ClientAppOf(HttpRequest request)
    {
        var clientApp = request.Headers[ClientAppHeader].ToString();
        return KnownClientApps.Contains(clientApp) ? clientApp : UnknownClientApp;
    }
}
