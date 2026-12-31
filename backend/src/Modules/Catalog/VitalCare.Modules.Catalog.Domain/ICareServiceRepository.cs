namespace VitalCare.Modules.Catalog.Domain;

public interface ICareServiceRepository
{
    /// <summary>The services of the current provider, by name.</summary>
    Task<IReadOnlyList<CareService>> ListAsync(CancellationToken cancellationToken);
}
