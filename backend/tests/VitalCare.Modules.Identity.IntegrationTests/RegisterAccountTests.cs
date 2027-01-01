using System.Collections.Concurrent;
using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using VitalCare.Modules.Identity.Infrastructure;
using VitalCare.Modules.Identity.Infrastructure.Controllers;
using VitalCare.Modules.Identity.Infrastructure.Emails;
using VitalCare.Shared.Infrastructure.IntegrationTests;

namespace VitalCare.Modules.Identity.IntegrationTests;

/// <summary>HU-001, through the real API and a real database. Only the delivery of the emails is replaced.</summary>
public sealed class RegisterAccountTests(PostgresFixture database) : IClassFixture<PostgresFixture>
{
    private const string PortalUrl = "https://portal.example.com";
    private const string Password = "una frase larga";
    private const string OtherPassword = "otra frase larga";

    [Fact]
    public async Task A_new_email_gets_an_account_after_opening_the_link()
    {
        await using var api = new TestApi(database);
        const string email = "o'brien+nueva@example.com";

        var registered = await api.RegisterAsync(email, Password);
        var verifiedBefore = await IsVerifiedAsync(email);
        var verified = await api.VerifyAsync(api.LastLink(email), Password);

        registered.StatusCode.ShouldBe(HttpStatusCode.Accepted);
        verifiedBefore.ShouldBe("false");
        verified.StatusCode.ShouldBe(HttpStatusCode.NoContent);
        (await IsVerifiedAsync(email)).ShouldBe("true");
    }

    [Fact]
    public async Task A_registered_email_gets_the_same_answer_and_keeps_its_password()
    {
        await using var api = new TestApi(database);
        const string email = "registrada@example.com";
        var first = await api.RegisterAsync(email, Password);
        await api.VerifyAsync(api.LastLink(email), Password);
        var hash = await PasswordHashAsync(email);

        var second = await api.RegisterAsync("REGISTRADA@example.com", OtherPassword);

        second.StatusCode.ShouldBe(first.StatusCode);
        (await second.Content.ReadAsStringAsync()).ShouldBe(await first.Content.ReadAsStringAsync());
        api.LastEmail("REGISTRADA@example.com").Subject.ShouldBe("Ya tienes una cuenta en VitalCare");
        (await PasswordHashAsync(email)).ShouldBe(hash);
    }

    [Fact]
    public async Task A_stranger_who_registers_the_email_cannot_have_it_verified_with_their_password()
    {
        await using var api = new TestApi(database);
        const string email = "victima@example.com";
        await api.RegisterAsync(email, Password);
        var ownerLink = api.LastLink(email);

        await api.RegisterAsync(email, OtherPassword);
        var withOldLink = await api.VerifyAsync(ownerLink, Password);
        var withStrangersLink = await api.VerifyAsync(api.LastLink(email), Password);

        withOldLink.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        withStrangersLink.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        (await IsVerifiedAsync(email)).ShouldBe("false");
    }

    [Fact]
    public async Task An_expired_link_does_not_verify_the_email()
    {
        await using var api = new TestApi(database, linkLifetime: TimeSpan.Zero);
        const string email = "vencida@example.com";
        await api.RegisterAsync(email, Password);

        var verified = await api.VerifyAsync(api.LastLink(email), Password);

        verified.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        (await IsVerifiedAsync(email)).ShouldBe("false");
    }

    [Fact]
    public async Task A_short_password_is_rejected_without_repeating_it()
    {
        await using var api = new TestApi(database);

        var response = await api.RegisterAsync("corta@example.com", "corta123");

        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        var body = await response.Content.ReadAsStringAsync();
        body.ShouldContain("password.too_short");
        body.ShouldNotContain("corta123");
    }

    [Fact]
    public async Task Too_many_requests_from_one_address_are_rejected()
    {
        await using var api = new TestApi(database);

        for (var request = 0; request < AccountRateLimit.RequestsPerWindow; request++)
        {
            (await api.RegisterAsync("limite@example.com", "corta")).StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        }

        (await api.RegisterAsync("limite@example.com", "corta")).StatusCode.ShouldBe(HttpStatusCode.TooManyRequests);
    }

    private async Task<string> IsVerifiedAsync(string email) => await ColumnAsync("email_confirmed::text", email);

    private async Task<string> PasswordHashAsync(string email) => await ColumnAsync("password_hash", email);

    private async Task<string> ColumnAsync(string column, string email) =>
        (await PostgresFixture.QueryStringsAsync(
            database.AppConnectionString,
            $"SELECT {column} FROM identity.accounts WHERE email = '{email.Replace("'", "''", StringComparison.Ordinal)}'"))
        .ShouldHaveSingleItem();

    private sealed class TestApi : IAsyncDisposable
    {
        private readonly SentEmails _emails = new();
        private readonly WebApplicationFactory<Program> _factory;
        private readonly HttpClient _client;

        public TestApi(PostgresFixture database, TimeSpan? linkLifetime = null)
        {
            _factory = new WebApplicationFactory<Program>().WithWebHostBuilder(host => host
                .UseSetting("ConnectionStrings:VitalCare", database.AppConnectionString)
                .UseSetting("Email:PortalUrl", PortalUrl)
                .ConfigureTestServices(services =>
                {
                    services.AddSingleton<IEmailSender>(_emails);
                    if (linkLifetime is { } lifetime)
                    {
                        services.Configure<DataProtectionTokenProviderOptions>(options => options.TokenLifespan = lifetime);
                    }
                }));
            _client = _factory.CreateClient();
        }

        public Task<HttpResponseMessage> RegisterAsync(string email, string password) =>
            _client.PostAsJsonAsync("/identity/accounts", new RegisterAccountRequest(email, password));

        public Task<HttpResponseMessage> VerifyAsync(Uri link, string password)
        {
            var parameters = link.Fragment.TrimStart('#').Split('&')
                .Select(parameter => parameter.Split('=', 2))
                .ToDictionary(parts => parts[0], parts => Uri.UnescapeDataString(parts[1]));
            return _client.PostAsJsonAsync(
                "/identity/accounts/verification",
                new VerifyEmailRequest(Guid.Parse(parameters["account"]), parameters["token"], password));
        }

        public SentEmail LastEmail(string recipient) => _emails.Sent.Last(email => email.Recipient == recipient);

        public Uri LastLink(string recipient) =>
            new(LastEmail(recipient).Body.Split('\n').Single(line => line.StartsWith($"{PortalUrl}/verificar-correo#", StringComparison.Ordinal)));

        public async ValueTask DisposeAsync()
        {
            _client.Dispose();
            await _factory.DisposeAsync();
        }
    }

    private sealed class SentEmails : IEmailSender
    {
        public ConcurrentQueue<SentEmail> Sent { get; } = new();

        public Task SendAsync(string recipient, string subject, string body, CancellationToken cancellationToken)
        {
            Sent.Enqueue(new SentEmail(recipient, subject, body));
            return Task.CompletedTask;
        }
    }

    private sealed record SentEmail(string Recipient, string Subject, string Body);
}
