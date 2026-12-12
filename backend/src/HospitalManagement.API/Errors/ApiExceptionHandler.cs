using System.ComponentModel.DataAnnotations;
using HospitalManagement.Application.Abstractions.Persistence;
using HospitalManagement.Domain.Common;
using Microsoft.AspNetCore.Diagnostics;

namespace HospitalManagement.API.Errors;

internal sealed class ApiExceptionHandler(ILogger<ApiExceptionHandler> logger) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(
        HttpContext httpContext,
        Exception exception,
        CancellationToken cancellationToken)
    {
        var (status, detail) = exception switch
        {
            AccountEmailConflictException => (StatusCodes.Status409Conflict,
                "An account with this email already exists."),
            DomainException => (StatusCodes.Status422UnprocessableEntity,
                "The request violates a business rule."),
            ValidationException or ArgumentException => (StatusCodes.Status400BadRequest,
                "One or more request values are invalid."),
            _ => (StatusCodes.Status500InternalServerError,
                "An unexpected error occurred.")
        };

        if (status == StatusCodes.Status500InternalServerError)
        {
            logger.LogError(exception, "Unhandled request error. Trace ID: {TraceId}",
                httpContext.TraceIdentifier);
        }

        await Results.Problem(statusCode: status, detail: detail).ExecuteAsync(httpContext);
        return true;
    }
}
