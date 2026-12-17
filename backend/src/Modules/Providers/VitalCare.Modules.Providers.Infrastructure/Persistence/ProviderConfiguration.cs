using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using VitalCare.Modules.Providers.Domain;

namespace VitalCare.Modules.Providers.Infrastructure.Persistence;

/// <summary>
/// The provider registry is the tenant list itself, so it has no provider_id and no
/// row-level security policy. Only platform administration reads it.
/// </summary>
internal sealed class ProviderConfiguration : IEntityTypeConfiguration<Provider>
{
    private const int StatusMaxLength = 20;

    public void Configure(EntityTypeBuilder<Provider> builder)
    {
        builder.ToTable("providers");
        builder.HasKey(provider => provider.Id);
        builder.Property(provider => provider.Id).ValueGeneratedNever();
        builder.Property(provider => provider.Name).HasMaxLength(Provider.NameMaxLength).IsRequired();
        builder.Property(provider => provider.Status).HasConversion<string>().HasMaxLength(StatusMaxLength).IsRequired();
        builder.Property(provider => provider.CreatedAt).IsRequired();
    }
}
