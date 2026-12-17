namespace VitalCare.Shared.Kernel;

/// <summary>The provider (tenant) the current request acts for, or null when there is none.</summary>
public interface ITenantContext
{
    Guid? ProviderId { get; }
}
