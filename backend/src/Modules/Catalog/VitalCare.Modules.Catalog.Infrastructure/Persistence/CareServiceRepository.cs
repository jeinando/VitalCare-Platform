using Microsoft.EntityFrameworkCore;
using VitalCare.Modules.Catalog.Domain;

namespace VitalCare.Modules.Catalog.Infrastructure.Persistence;

internal sealed class CareServiceRepository(CatalogDbContext database) : ICareServiceRepository
{
    public async Task<IReadOnlyList<CareService>> ListAsync(CancellationToken cancellationToken) =>
        await database.Services.AsNoTracking().OrderBy(service => service.Name).ToListAsync(cancellationToken);
}
