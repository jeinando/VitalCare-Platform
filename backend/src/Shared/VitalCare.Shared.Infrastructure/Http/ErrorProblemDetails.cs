using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.Extensions.DependencyInjection;
using VitalCare.Shared.Kernel;

namespace VitalCare.Shared.Infrastructure.Http;

/// <summary>
/// The only translation from <see cref="Error"/> to HTTP (ADR-008). The response carries the error code,
/// never the description, which is for developers and could contain personal data.
/// </summary>
public static class ErrorProblemDetails
{
    public const string CodeExtension = "code";

    private static readonly Error InvalidRequest =
        Error.Validation("request.invalid", "The request could not be bound to the action parameters.");

    public static ObjectResult ToProblem(this Error error)
    {
        var status = StatusCodeOf(error.Type);
        var problem = new ProblemDetails
        {
            Status = status,
            Title = ReasonPhrases.GetReasonPhrase(status),
            Extensions = { [CodeExtension] = error.Code },
        };
        return new ObjectResult(problem) { StatusCode = status };
    }

    /// <summary>
    /// Requests that [ApiController] rejects before the action runs use the same format.
    /// The default response repeats the submitted values, which can be personal data.
    /// </summary>
    public static IMvcBuilder AddErrorProblemDetails(this IMvcBuilder builder) =>
        builder.ConfigureApiBehaviorOptions(options =>
            options.InvalidModelStateResponseFactory = _ => InvalidRequest.ToProblem());

    private static int StatusCodeOf(ErrorType type) => type switch
    {
        ErrorType.Validation => StatusCodes.Status400BadRequest,
        ErrorType.Unauthorized => StatusCodes.Status401Unauthorized,
        ErrorType.Forbidden => StatusCodes.Status403Forbidden,
        ErrorType.NotFound => StatusCodes.Status404NotFound,
        ErrorType.Conflict => StatusCodes.Status409Conflict,
        ErrorType.Failure => StatusCodes.Status422UnprocessableEntity,
        _ => throw new ArgumentOutOfRangeException(nameof(type), type, "Unknown error type."),
    };
}
