using System.Net;
using System.Text.Json;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.DependencyInjection;
using VitalCare.Shared.Infrastructure.Http;
using VitalCare.Shared.Kernel;

namespace VitalCare.Shared.Infrastructure.IntegrationTests;

/// <summary>Real HTTP responses for the errors that controllers return.</summary>
public sealed class ErrorProblemDetailsTests : IAsyncLifetime
{
    private readonly WebApplication _app = CreateApp();

    public Task InitializeAsync() => _app.StartAsync();

    public Task DisposeAsync() => _app.DisposeAsync().AsTask();

    [Theory]
    [InlineData(ErrorType.Validation, 400)]
    [InlineData(ErrorType.Unauthorized, 401)]
    [InlineData(ErrorType.Forbidden, 403)]
    [InlineData(ErrorType.NotFound, 404)]
    [InlineData(ErrorType.Conflict, 409)]
    [InlineData(ErrorType.Failure, 422)]
    public async Task An_error_becomes_problem_details_without_its_description(ErrorType type, int expectedStatus)
    {
        var (response, body) = await GetAsync($"probe/errors/{type}");

        ((int)response.StatusCode).ShouldBe(expectedStatus);
        response.Content.Headers.ContentType?.MediaType.ShouldBe("application/problem+json");
        CodeOf(body).ShouldBe("probe.failed");
        body.ShouldNotContain(ProbeController.PrivateDescription);
    }

    [Fact]
    public async Task An_invalid_request_does_not_repeat_the_submitted_value()
    {
        var (response, body) = await GetAsync("probe/numbers?number=private-value");

        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        CodeOf(body).ShouldBe("request.invalid");
        body.ShouldNotContain("private-value");
    }

    private static WebApplication CreateApp()
    {
        var builder = WebApplication.CreateBuilder();
        builder.WebHost.UseUrls("http://127.0.0.1:0");
        builder.Services.AddControllers()
            .AddErrorProblemDetails()
            .AddApplicationPart(typeof(ProbeController).Assembly);
        var app = builder.Build();
        app.MapControllers();
        return app;
    }

    private static string? CodeOf(string body) =>
        JsonDocument.Parse(body).RootElement.GetProperty(ErrorProblemDetails.CodeExtension).GetString();

    private async Task<(HttpResponseMessage Response, string Body)> GetAsync(string path)
    {
        using var client = new HttpClient { BaseAddress = new Uri(_app.Urls.Single()) };
        var response = await client.GetAsync(new Uri(path, UriKind.Relative));
        return (response, await response.Content.ReadAsStringAsync());
    }
}

/// <summary>Exists only in the tests. It must be public for ASP.NET Core to find it.</summary>
[ApiController]
[Route("probe")]
public sealed class ProbeController : ControllerBase
{
    public const string PrivateDescription = "private description";

    [HttpGet("errors/{type}")]
    [AllowAnonymous]
    public ActionResult Fail(ErrorType type)
    {
        var result = Result.Failure(new Error("probe.failed", PrivateDescription, type));
        return result.IsSuccess ? Ok() : result.Error.ToProblem();
    }

    [HttpGet("numbers")]
    [AllowAnonymous]
    public ActionResult<int> Echo(int number) => Ok(number);
}
