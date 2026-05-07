using Microsoft.AspNetCore.Mvc;
using TaskTracker.Core.Entities;

namespace TaskTracker.API.Extensions;

public static class ValidationResponseExtensions
{
    /// <summary>
    /// Overrides ASP.NET Core's default 400 response factory to produce cleaner,
    /// client-friendly validation error messages.
    /// </summary>
    public static IServiceCollection AddValidationErrorResponse(this IServiceCollection services)
    {
        return services.Configure<ApiBehaviorOptions>(options =>
        {
            // Invoked automatically by [ApiController] when ModelState is invalid,
            // before the request reaches the controller action.
            options.InvalidModelStateResponseFactory = ctx =>
            {
                var allowed = string.Join(", ", Enum.GetNames<TaskItemStatus>());

                var errors = ctx.ModelState
                    // Skip the phantom "request field is required" entry added by ASP.NET Core
                    // when JSON deserialisation fails entirely (e.g. invalid enum value).
                    .Where(kv => kv.Key != "request" && kv.Value?.Errors.Count > 0)
                    .ToDictionary(
                        // Normalise JSON path keys like "$.status" → "status".
                        kv => kv.Key.StartsWith("$.") ? kv.Key[2..] : kv.Key,
                        kv => kv.Value!.Errors
                            .Select(e => e.ErrorMessage.Contains("TaskItemStatus")
                                ? $"Invalid value. Allowed values: {allowed}."
                                : e.ErrorMessage)
                            .ToArray());

                return new BadRequestObjectResult(new { status = 400, title = "Validation failed", errors });
            };
        });
    }
}
