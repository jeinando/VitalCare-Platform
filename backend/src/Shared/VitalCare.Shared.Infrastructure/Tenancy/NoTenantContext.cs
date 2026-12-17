using VitalCare.Shared.Kernel;

namespace VitalCare.Shared.Infrastructure.Tenancy;

/// <summary>
/// Default until authentication resolves the provider from the user (Identity module).
/// With no provider, row-level security hides every business row: isolation fails closed.
/// </summary>
public sealed class NoTenantContext : ITenantContext
{
    public Guid? ProviderId => null;
}
