using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using VitalCare.Modules.Identity.Application.Accounts;
using VitalCare.Modules.Identity.Application.Accounts.RegisterAccount;
using VitalCare.Modules.Identity.Application.Accounts.VerifyEmail;
using VitalCare.Modules.Identity.Domain;
using VitalCare.Modules.Identity.Infrastructure.Accounts;
using VitalCare.Modules.Identity.Infrastructure.Emails;
using VitalCare.Modules.Identity.Infrastructure.Persistence;
using VitalCare.Shared.Infrastructure;
using VitalCare.Shared.Kernel.Messaging;

namespace VitalCare.Modules.Identity.Infrastructure;

public static class IdentityModule
{
    private const int PasswordHashIterations = 210_000;

    private static readonly TimeSpan VerificationLifetime = TimeSpan.FromHours(24);

    public static IServiceCollection AddIdentityModule(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        services.AddScoped<IAccountStore, AccountStore>();
        services.AddScoped<ICommandHandler<RegisterAccountCommand>, RegisterAccountHandler>();
        services.AddScoped<ICommandHandler<VerifyEmailCommand>, VerifyEmailHandler>();
        return services
            .AddAccounts()
            .AddAccountEmails(configuration)
            .AddAccountRateLimit()
            .AddModuleDbContext<IdentityDbContext>(configuration, IdentityDbContext.SchemaName);
    }

    private static IServiceCollection AddAccounts(this IServiceCollection services)
    {
        // Signs the tokens of the links. App Service keeps its keys between restarts and deployments.
        services.AddDataProtection().SetApplicationName("VitalCare");
        services.Configure<PasswordHasherOptions>(options => options.IterationCount = PasswordHashIterations);
        services.Configure<DataProtectionTokenProviderOptions>(options => options.TokenLifespan = VerificationLifetime);
        services
            .AddIdentityCore<IdentityUser<Guid>>(options =>
            {
                options.User.RequireUniqueEmail = true;
                // PasswordRules decides what a password must meet, before Identity sees it.
                options.Password = new PasswordOptions
                {
                    RequiredLength = PasswordRules.MinLength,
                    RequireDigit = false,
                    RequireLowercase = false,
                    RequireUppercase = false,
                    RequireNonAlphanumeric = false,
                };
            })
            .AddEntityFrameworkStores<IdentityDbContext>()
            .AddTokenProvider<DataProtectorTokenProvider<IdentityUser<Guid>>>(TokenOptions.DefaultProvider);
        return services;
    }

    private static IServiceCollection AddAccountEmails(this IServiceCollection services, IConfiguration configuration)
    {
        var section = configuration.GetSection(EmailOptions.SectionName);
        services.Configure<EmailOptions>(section);
        services.AddLocalization();
        services.AddScoped<IAccountEmails, AccountEmails>();
        return string.IsNullOrEmpty(section[nameof(EmailOptions.Endpoint)])
            ? services.AddSingleton<IEmailSender, DevelopmentEmailSender>()
            : services.AddSingleton<IEmailSender, AzureEmailSender>();
    }
}
