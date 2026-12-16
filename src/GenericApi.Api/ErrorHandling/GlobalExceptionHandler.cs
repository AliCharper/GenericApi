using GenericApi.Application.Exceptions;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;

namespace GenericApi.Api.ErrorHandling;

/// <summary>
/// The single place where exceptions become HTTP responses (RFC 9457 ProblemDetails).
/// Nothing else in the solution catches exceptions to shape a response.
/// </summary>
internal sealed class GlobalExceptionHandler(
    IProblemDetailsService problemDetails,
    IHostEnvironment environment,
    ILogger<GlobalExceptionHandler> logger) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(HttpContext context, Exception exception, CancellationToken ct)
    {
        // The client went away; there is nobody to answer.
        if (exception is OperationCanceledException && context.RequestAborted.IsCancellationRequested)
            return true;

        var (status, code, title) = exception switch
        {
            AppException app => (app.StatusCode, app.Code, app.Message),
            BadHttpRequestException bad => (bad.StatusCode, "bad_request", "The request could not be read. Check that the body is valid JSON."),
            _ => (StatusCodes.Status500InternalServerError, "internal_error", "An unexpected error occurred."),
        };

        if (status >= 500)
            logger.LogError(exception, "Unhandled exception on {Method} {Path}", context.Request.Method, context.Request.Path);
        else
            logger.LogInformation("{Code} on {Method} {Path}: {Message}", code, context.Request.Method, context.Request.Path, exception.Message);

        var problem = new ProblemDetails { Status = status, Title = title };
        problem.Extensions["code"] = code;

        if (exception is ValidationException validation)
            problem.Extensions["errors"] = validation.Errors;

        // Internal details only ever leave the machine in Development.
        if (status >= 500 && environment.IsDevelopment())
            problem.Detail = exception.ToString();

        context.Response.StatusCode = status;
        return await problemDetails.TryWriteAsync(new ProblemDetailsContext
        {
            HttpContext = context,
            ProblemDetails = problem,
            Exception = exception,
        });
    }
}
