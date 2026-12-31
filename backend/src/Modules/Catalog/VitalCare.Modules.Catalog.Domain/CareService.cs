using VitalCare.Shared.Kernel;

namespace VitalCare.Modules.Catalog.Domain;

/// <summary>A care service that a provider offers to its clients.</summary>
public sealed class CareService : Entity<Guid>
{
    public const int NameMaxLength = 100;
    public const int DescriptionMaxLength = 500;

    public CareService(Guid id, Guid providerId, string name, string description)
        : base(id)
    {
        ProviderId = providerId;
        Name = name;
        Description = description;
    }

    public Guid ProviderId { get; private init; }

    public string Name { get; private set; }

    public string Description { get; private set; }
}
