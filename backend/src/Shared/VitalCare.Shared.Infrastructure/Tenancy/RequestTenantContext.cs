using Microsoft.AspNetCore.Http;
using VitalCare.Shared.Kernel;

namespace VitalCare.Shared.Infrastructure.Tenancy;

/// <summary>
/// The provider of the current request. Until authentication resolves it from the user (Identity module),
/// only actions marked with <see cref="PublicProviderDataAttribute"/> have one; everywhere else there is
/// no provider and row-level security hides every business row: isolation fails closed.
/// </summary>
public sealed class RequestTenantContext(IHttpContextAccessor httpContextAccessor) : ITenantContext
{
    /// <summary>VitalCare, the only provider so far. The Providers module's migrations register it.</summary>
    public static readonly Guid PublicProviderId = new("5b0f6c0e-7d0a-4c53-9a53-0f2f4a1c9e11");

    public Guid? ProviderId =>
        httpContextAccessor.HttpContext?.GetEndpoint()?.Metadata.GetMetadata<PublicProviderDataAttribute>() is null
            ? null
            : PublicProviderId;
}
