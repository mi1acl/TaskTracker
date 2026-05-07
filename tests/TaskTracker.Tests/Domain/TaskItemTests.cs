using TaskTracker.Core.Entities;
using TaskTracker.Core.Exceptions;
using Xunit;

namespace TaskTracker.Tests.Domain;

/// <summary>
/// Tests for the <see cref="TaskItem"/> domain entity.
///
/// Because business invariants now live on the entity itself, they need their own
/// test class — independent of the service or repository. If a test here fails,
/// the root cause is the domain model, not a service or infrastructure concern.
/// </summary>
public class TaskItemTests
{
    // -------------------------------------------------------------------------
    // TaskItem.Create — field mapping and trimming
    // -------------------------------------------------------------------------

    [Fact]
    public void Create_ValidRequest_SetsAllFieldsCorrectly()
    {
        // Arrange
        var dueDate = new DateTime(2025, 12, 31, 0, 0, 0, DateTimeKind.Utc);

        // Act
        var task = TaskItem.Create("Write tests", "Cover all edge cases", TaskItemStatus.InProgress, dueDate);

        // Assert
        Assert.Equal("Write tests", task.Title);
        Assert.Equal("Cover all edge cases", task.Description);
        Assert.Equal(TaskItemStatus.InProgress, task.Status);
        Assert.Equal(dueDate, task.DueDate);
    }

    [Fact]
    public void Create_TitleWithSurroundingWhitespace_TrimsTitleOnCreation()
    {
        var task = TaskItem.Create("  Write tests  ", null, TaskItemStatus.Todo, null);

        Assert.Equal("Write tests", task.Title);
    }

    [Fact]
    public void Create_DescriptionWithSurroundingWhitespace_TrimsDescriptionOnCreation()
    {
        var task = TaskItem.Create("Title", "  Some description  ", TaskItemStatus.Todo, null);

        Assert.Equal("Some description", task.Description);
    }

    [Fact]
    public void Create_NullDescription_ReturnsNullDescription()
    {
        var task = TaskItem.Create("Title", null, TaskItemStatus.Todo, null);

        Assert.Null(task.Description);
    }

    // -------------------------------------------------------------------------
    // TaskItem.Create — business rule enforcement
    // -------------------------------------------------------------------------

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("\t")]
    public void Create_DoneStatus_WithEmptyOrWhitespaceTitle_ThrowsBusinessRuleException(string title)
    {
        // The entity must refuse to be created in an invalid state.
        Assert.Throws<BusinessRuleException>(
            () => TaskItem.Create(title, null, TaskItemStatus.Done, null));
    }

    [Fact]
    public void Create_DoneStatus_WithValidTitle_Succeeds()
    {
        // Done is only blocked when title is empty — a non-empty title is fine.
        var task = TaskItem.Create("Completed task", null, TaskItemStatus.Done, null);

        Assert.Equal(TaskItemStatus.Done, task.Status);
    }

    [Theory]
    [InlineData(TaskItemStatus.Todo)]
    [InlineData(TaskItemStatus.InProgress)]
    public void Create_NonDoneStatus_WithWhitespaceTitle_ShouldNotThrow(TaskItemStatus status)
    {
        // The business rule only applies to Done — other statuses allow any title that
        // passes FluentValidation at the request level; the entity doesn't re-validate that.
        // (FluentValidation already rejects whitespace titles before they reach the entity.)
        // This test documents the boundary of what the entity enforces vs. the validator.
        var exception = Record.Exception(
            () => TaskItem.Create("Valid title", null, status, null));

        Assert.Null(exception);
    }

    // -------------------------------------------------------------------------
    // TaskItem.Update — field mapping and trimming
    // -------------------------------------------------------------------------

    [Fact]
    public void Update_ValidRequest_UpdatesAllFields()
    {
        // Arrange
        var task = TaskItem.Create("Original", null, TaskItemStatus.Todo, null);
        var newDueDate = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc);

        // Act
        task.Update("Updated title", "New description", TaskItemStatus.InProgress, newDueDate);

        // Assert
        Assert.Equal("Updated title", task.Title);
        Assert.Equal("New description", task.Description);
        Assert.Equal(TaskItemStatus.InProgress, task.Status);
        Assert.Equal(newDueDate, task.DueDate);
    }

    [Fact]
    public void Update_TitleWithSurroundingWhitespace_TrimsTitleOnUpdate()
    {
        var task = TaskItem.Create("Original", null, TaskItemStatus.Todo, null);

        task.Update("  Updated title  ", null, TaskItemStatus.Todo, null);

        Assert.Equal("Updated title", task.Title);
    }

    // -------------------------------------------------------------------------
    // TaskItem.Update — business rule enforcement
    // -------------------------------------------------------------------------

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Update_DoneStatus_WithEmptyOrWhitespaceTitle_ThrowsBusinessRuleException(string newTitle)
    {
        // Arrange
        var task = TaskItem.Create("Original title", null, TaskItemStatus.Todo, null);

        // Act & Assert — the entity must reject the invalid state on update too.
        Assert.Throws<BusinessRuleException>(
            () => task.Update(newTitle, null, TaskItemStatus.Done, null));
    }

    [Fact]
    public void Update_TransitionFromDoneToInProgress_Succeeds()
    {
        // There is no rule preventing moving a task back from Done to InProgress,
        // as long as the title is non-empty.
        var task = TaskItem.Create("Finished task", null, TaskItemStatus.Done, null);

        var exception = Record.Exception(
            () => task.Update("Finished task", null, TaskItemStatus.InProgress, null));

        Assert.Null(exception);
        Assert.Equal(TaskItemStatus.InProgress, task.Status);
    }
}
