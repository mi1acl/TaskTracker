using FluentValidation.TestHelper;
using TaskTracker.API.Validators;
using TaskTracker.Core.DTOs;
using TaskTracker.Core.Entities;
using Xunit;

namespace TaskTracker.Tests.Validators;

/// <summary>
/// Tests for FluentValidation rules on <see cref="CreateTaskRequest"/> and <see cref="UpdateTaskRequest"/>.
/// Pure unit tests — no database, no HTTP stack, no service layer.
///
/// Note the separation of concerns: these tests cover *input validation* (is the request
/// well-formed?), while <see cref="TaskTracker.Tests.Domain.TaskItemTests"/> covers the
/// *business rule* (is the request semantically valid per domain logic?).
/// </summary>
public class ValidatorTests
{
    private readonly CreateTaskRequestValidator _createValidator = new();
    private readonly UpdateTaskRequestValidator _updateValidator = new();

    // -------------------------------------------------------------------------
    // Title — empty / whitespace (applies to both Create and Update)
    // -------------------------------------------------------------------------

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void CreateTask_EmptyOrWhitespaceTitle_ShouldHaveValidationError(string title)
    {
        var request = new CreateTaskRequest { Title = title, Status = TaskItemStatus.Todo };
        var result = _createValidator.TestValidate(request);
        result.ShouldHaveValidationErrorFor(x => x.Title);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void UpdateTask_EmptyOrWhitespaceTitle_ShouldHaveValidationError(string title)
    {
        var request = new UpdateTaskRequest { Title = title, Status = TaskItemStatus.Todo };
        var result = _updateValidator.TestValidate(request);
        result.ShouldHaveValidationErrorFor(x => x.Title);
    }

    // -------------------------------------------------------------------------
    // Title — specific error messages
    // -------------------------------------------------------------------------

    [Fact]
    public void CreateTask_EmptyTitle_ShouldReturnRequiredMessage()
    {
        var request = new CreateTaskRequest { Title = "", Status = TaskItemStatus.Todo };
        var result = _createValidator.TestValidate(request);
        result.ShouldHaveValidationErrorFor(x => x.Title)
              .WithErrorMessage("Title is required.");
    }

    [Fact]
    public void UpdateTask_EmptyTitle_ShouldReturnRequiredMessage()
    {
        var request = new UpdateTaskRequest { Title = "", Status = TaskItemStatus.Todo };
        var result = _updateValidator.TestValidate(request);
        result.ShouldHaveValidationErrorFor(x => x.Title)
              .WithErrorMessage("Title is required.");
    }

    // -------------------------------------------------------------------------
    // Title — max length boundary tests
    // -------------------------------------------------------------------------

    [Theory]
    [InlineData(101)]
    [InlineData(200)]
    public void CreateTask_TitleExceedsMaxLength_ShouldHaveValidationError(int length)
    {
        var request = new CreateTaskRequest
        {
            Title = new string('a', length),
            Status = TaskItemStatus.Todo
        };
        var result = _createValidator.TestValidate(request);
        result.ShouldHaveValidationErrorFor(x => x.Title)
              .WithErrorMessage("Title must not exceed 100 characters.");
    }

    [Theory]
    [InlineData(1)]
    [InlineData(50)]
    [InlineData(100)]
    public void CreateTask_TitleAtOrBelowMaxLength_ShouldNotHaveValidationError(int length)
    {
        var request = new CreateTaskRequest
        {
            Title = new string('a', length),
            Status = TaskItemStatus.Todo
        };
        var result = _createValidator.TestValidate(request);
        result.ShouldNotHaveValidationErrorFor(x => x.Title);
    }

    // -------------------------------------------------------------------------
    // Status — invalid enum values
    // -------------------------------------------------------------------------

    [Theory]
    [InlineData(-1)]
    [InlineData(99)]
    [InlineData(100)]
    public void CreateTask_InvalidStatus_ShouldHaveValidationError(int statusValue)
    {
        var request = new CreateTaskRequest
        {
            Title = "Valid title",
            Status = (TaskItemStatus)statusValue
        };
        var result = _createValidator.TestValidate(request);
        result.ShouldHaveValidationErrorFor(x => x.Status)
              .WithErrorMessage("Status must be one of: Todo, InProgress, Done.");
    }

    [Theory]
    [InlineData(TaskItemStatus.Todo)]
    [InlineData(TaskItemStatus.InProgress)]
    [InlineData(TaskItemStatus.Done)]
    public void CreateTask_ValidStatus_ShouldNotHaveValidationError(TaskItemStatus status)
    {
        var request = new CreateTaskRequest { Title = "Valid title", Status = status };
        var result = _createValidator.TestValidate(request);
        result.ShouldNotHaveValidationErrorFor(x => x.Status);
    }

    // -------------------------------------------------------------------------
    // Description — max length
    // -------------------------------------------------------------------------

    [Fact]
    public void CreateTask_DescriptionExceedsMaxLength_ShouldHaveValidationError()
    {
        var request = new CreateTaskRequest
        {
            Title = "Valid title",
            Description = new string('a', 501),
            Status = TaskItemStatus.Todo
        };
        var result = _createValidator.TestValidate(request);
        result.ShouldHaveValidationErrorFor(x => x.Description)
              .WithErrorMessage("Description must not exceed 500 characters.");
    }

    [Fact]
    public void CreateTask_NullDescription_ShouldNotHaveValidationError()
    {
        var request = new CreateTaskRequest
        {
            Title = "Valid title",
            Description = null,
            Status = TaskItemStatus.Todo
        };
        var result = _createValidator.TestValidate(request);
        result.ShouldNotHaveValidationErrorFor(x => x.Description);
    }

    // -------------------------------------------------------------------------
    // Happy path — completely valid requests
    // -------------------------------------------------------------------------

    [Fact]
    public void CreateTask_ValidRequest_ShouldHaveNoValidationErrors()
    {
        var request = new CreateTaskRequest
        {
            Title = "Write unit tests",
            Description = "Cover validation failures and the Done business rule.",
            Status = TaskItemStatus.InProgress,
            DueDate = DateTime.UtcNow.AddDays(7)
        };
        _createValidator.TestValidate(request).ShouldNotHaveAnyValidationErrors();
    }

    [Fact]
    public void UpdateTask_ValidRequest_ShouldHaveNoValidationErrors()
    {
        var request = new UpdateTaskRequest
        {
            Title = "Refactored task name",
            Status = TaskItemStatus.Done
        };
        _updateValidator.TestValidate(request).ShouldNotHaveAnyValidationErrors();
    }

    [Fact]
    public void UpdateTask_TitleExceeds100Chars_ShouldHaveValidationError()
    {
        var request = new UpdateTaskRequest
        {
            Title = new string('b', 101),
            Status = TaskItemStatus.Done
        };
        var result = _updateValidator.TestValidate(request);
        result.ShouldHaveValidationErrorFor(x => x.Title);
    }
}
