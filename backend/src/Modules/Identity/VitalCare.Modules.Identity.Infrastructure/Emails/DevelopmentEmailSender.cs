using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace VitalCare.Modules.Identity.Infrastructure.Emails;

/// <summary>
/// Writes the email to the console, to follow its link without sending anything. It refuses to run outside
/// development, where a log must never hold a verification link.
/// </summary>
internal sealed partial class DevelopmentEmailSender : IEmailSender
{
    private readonly ILogger<DevelopmentEmailSender> _logger;

    public DevelopmentEmailSender(IHostEnvironment environment, ILogger<DevelopmentEmailSender> logger)
    {
        if (!environment.IsDevelopment())
        {
            throw new InvalidOperationException($"{EmailOptions.SectionName}:{nameof(EmailOptions.Endpoint)} is not set.");
        }

        _logger = logger;
    }

    public Task SendAsync(string recipient, string subject, string body, CancellationToken cancellationToken)
    {
        LogEmail(subject, body);
        return Task.CompletedTask;
    }

    [LoggerMessage(LogLevel.Information, "Email not sent in development. {Subject}\n{Body}")]
    private partial void LogEmail(string subject, string body);
}
