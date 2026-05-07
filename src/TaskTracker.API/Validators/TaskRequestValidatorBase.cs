using FluentValidation;
using TaskTracker.Core.DTOs;

namespace TaskTracker.API.Validators;

/// <summary>
/// Shared FluentValidation rules for both Create and Update request DTOs.
/// </summary>
public abstract class TaskRequestValidatorBase<T> : AbstractValidator<T>
    where T : ITaskRequest
{
    protected TaskRequestValidatorBase()
    {
        RuleFor(x => x.Title)
            .NotEmpty()
                .WithMessage("Title is required.")
            .NotEqual("string", StringComparer.OrdinalIgnoreCase)
                .WithMessage("Title cannot be 'string'.")   // guards against Swagger UI default value
            .MaximumLength(100)
                .WithMessage("Title must not exceed 100 characters.");

        RuleFor(x => x.Description)
            .MaximumLength(500)
                .WithMessage("Description must not exceed 500 characters.")
            .NotEqual("string", StringComparer.OrdinalIgnoreCase)
                .WithMessage("Description cannot be 'string'.");

        RuleFor(x => x.Status)
            .IsInEnum()
                .WithMessage("Status must be one of: Todo, InProgress, Done.");
    }
}
