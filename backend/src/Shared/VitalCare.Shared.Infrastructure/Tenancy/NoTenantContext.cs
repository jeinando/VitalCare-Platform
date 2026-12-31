using VitalCare.Shared.Kernel;

namespace VitalCare.Shared.Infrastructure.Tenancy;

/// <summary>
/// For the dotnet-ef tool, which has no request. With no provider, row-level security hides every
/// business row: isolation fails closed.
/// </summary>
public sealed class NoTenantContext : ITenantContext
{
    public Guid? ProviderId => null;
}
