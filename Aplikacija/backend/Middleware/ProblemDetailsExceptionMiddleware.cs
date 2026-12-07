using Microsoft.AspNetCore.Diagnostics;
using Microsoft.EntityFrameworkCore;
using TrenboloneAPI.Errors;

namespace TrenboloneAPI.Middleware;

public static class ProblemDetailsExceptionMiddleware
{
    public static void UseApiProblemDetails(this WebApplication app)
    {
        app.UseExceptionHandler(errorApp =>
        {
            errorApp.Run(async context =>
            {
                var feature = context.Features.Get<IExceptionHandlerFeature>();
                var exception = feature?.Error;
                var logger = context.RequestServices
                    .GetRequiredService<ILoggerFactory>()
                    .CreateLogger("ProblemDetails");

                var (statusCode, title, detail) = MapException(exception);

                if (statusCode == StatusCodes.Status500InternalServerError)
                    logger.LogError(exception, "Unhandled exception while processing request.");
                else
                    logger.LogWarning(exception, "Handled API exception.");

                context.Response.StatusCode = statusCode;
                context.Response.ContentType = "application/problem+json";

                await context.Response.WriteAsJsonAsync(new ProblemDetails
                {
                    Status = statusCode,
                    Title = title,
                    Detail = detail,
                    Instance = context.Request.Path
                });
            });
        });
    }

    private static (int StatusCode, string Title, string Detail) MapException(Exception? exception)
    {
        return exception switch
        {
            ApiException apiException => (apiException.StatusCode, apiException.Title, apiException.Message),
            UnauthorizedAccessException => (StatusCodes.Status403Forbidden, "Forbidden", "You do not have permission to perform this action."),
            ArgumentException argumentException => (StatusCodes.Status400BadRequest, "Bad Request", argumentException.Message),
            KeyNotFoundException keyNotFoundException => (StatusCodes.Status404NotFound, "Not Found", keyNotFoundException.Message),
            DbUpdateException dbUpdateException when DatabaseExceptionClassifier.IsConflict(dbUpdateException) =>
                (StatusCodes.Status409Conflict, "Conflict", "A database constraint prevented this operation."),
            _ => (StatusCodes.Status500InternalServerError, "Internal Server Error", "An unexpected error occurred.")
        };
    }
}
