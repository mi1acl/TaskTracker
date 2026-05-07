using Microsoft.AspNetCore.Diagnostics;
using TaskTracker.Core.Exceptions;

namespace TaskTracker.API.Middleware;

/// <summary>
/// Centralized exception handler that maps domain exceptions to RFC 7807 ProblemDetails responses.
///
/// Keeping this logic here means controllers stay free of try/catch blocks and every
/// exception type is handled consistently across the entire API surface.
/// </summary>
public class GlobalExceptionHandler : IExceptionHandler
{
    private readonly IProblemDetailsService _problemDetailsService;

    public GlobalExceptionHandler(IProblemDetailsService problemDetailsService)
        => _problemDetailsService = problemDetailsService;

    public async ValueTask<bool> TryHandleAsync(
        HttpContext httpContext,
        Exception exception,
        CancellationToken cancellationToken)
    {
        var (status, title) = exception switch
        {
            // 422: request was well-formed but violated a domain business rule.
            BusinessRuleException   => (422, "Business Rule Violation"),
            // 404: the requested resource does not exist.
            NotFoundException       => (404, "Not Found"),
            // 401: caller is not authenticated.
            UnauthorizedException   => (401, "Unauthorized"),
            // 500: unexpected; don't leak internal details.
            _                       => (500, "An unexpected error occurred")
        };

        httpContext.Response.StatusCode = status;

        return await _problemDetailsService.TryWriteAsync(new ProblemDetailsContext
        {
            HttpContext = httpContext,
            Exception = exception,
            ProblemDetails =
            {
                Status = status,
                Title = title,
                // Suppress detail on 500 to avoid leaking stack traces or internals.
                Detail = status == 500 ? null : exception.Message,
                Instance = httpContext.Request.Path
            }
        });
    }
}
