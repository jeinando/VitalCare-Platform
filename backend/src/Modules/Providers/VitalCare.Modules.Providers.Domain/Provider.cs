using VitalCare.Shared.Kernel;

namespace VitalCare.Modules.Providers.Domain;

/// <summary>
/// A care provider using the platform: the tenant of the multi-provider model (ADR-002).
/// Business tables of every module carry its id as provider_id.
/// </summary>
public sealed class Provider : Entity<Guid>
{
    public const int NameMaxLength = 200;

    public Provider(Guid id, string name, DateTimeOffset createdAt)
        : base(id)
    {
        Name = name;
        Status = ProviderStatus.Active;
        CreatedAt = createdAt;
    }

    public string Name { get; private set; }

    public ProviderStatus Status { get; private set; }

    public DateTimeOffset CreatedAt { get; private init; }
}
