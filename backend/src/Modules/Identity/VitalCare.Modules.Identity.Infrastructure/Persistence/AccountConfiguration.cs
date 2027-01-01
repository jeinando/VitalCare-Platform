using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using VitalCare.Modules.Identity.Application.Accounts.RegisterAccount;

namespace VitalCare.Modules.Identity.Infrastructure.Persistence;

/// <summary>
/// An account belongs to a person, not to a provider, so it has no provider_id and no row-level security (ADR-011).
/// Never add patient, health or payment data here.
/// </summary>
internal sealed class AccountConfiguration : IEntityTypeConfiguration<IdentityUser<Guid>>
{
    private const int UserNameMaxLength = 36;

    public void Configure(EntityTypeBuilder<IdentityUser<Guid>> builder)
    {
        builder.ToTable("accounts");
        builder.HasKey(account => account.Id);
        builder.Property(account => account.Id).ValueGeneratedNever();
        builder.Property(account => account.UserName).HasMaxLength(UserNameMaxLength).IsRequired();
        builder.Property(account => account.NormalizedUserName).HasMaxLength(UserNameMaxLength).IsRequired();
        builder.Property(account => account.Email).HasMaxLength(RegisterAccountValidator.EmailMaxLength).IsRequired();
        builder.Property(account => account.NormalizedEmail).HasMaxLength(RegisterAccountValidator.EmailMaxLength).IsRequired();
        builder.Property(account => account.PasswordHash).IsRequired();
        builder.Property(account => account.SecurityStamp).IsRequired();
        builder.Property(account => account.ConcurrencyStamp).IsConcurrencyToken();
        builder.Ignore(account => account.PhoneNumber);
        builder.Ignore(account => account.PhoneNumberConfirmed);
        builder.HasIndex(account => account.NormalizedUserName).IsUnique();
        builder.HasIndex(account => account.NormalizedEmail).IsUnique();
    }
}
