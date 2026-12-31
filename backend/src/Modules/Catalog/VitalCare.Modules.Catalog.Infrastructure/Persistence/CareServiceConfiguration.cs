using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using VitalCare.Modules.Catalog.Domain;

namespace VitalCare.Modules.Catalog.Infrastructure.Persistence;

internal sealed class CareServiceConfiguration : IEntityTypeConfiguration<CareService>
{
    public void Configure(EntityTypeBuilder<CareService> builder)
    {
        builder.ToTable("services");
        builder.HasKey(service => service.Id);
        builder.Property(service => service.Id).ValueGeneratedNever();
        builder.Property(service => service.ProviderId).IsRequired();
        builder.Property(service => service.Name).HasMaxLength(CareService.NameMaxLength).IsRequired();
        builder.Property(service => service.Description).HasMaxLength(CareService.DescriptionMaxLength).IsRequired();
        builder.HasIndex(service => new { service.ProviderId, service.Name }).IsUnique();
    }
}
