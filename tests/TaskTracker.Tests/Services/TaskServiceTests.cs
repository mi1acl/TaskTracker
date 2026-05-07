using Moq;
using TaskTracker.API.Services;
using TaskTracker.Core.DTOs;
using TaskTracker.Core.Entities;
using TaskTracker.Core.Exceptions;
using TaskTracker.Core.Interfaces;
using Xunit;

namespace TaskTracker.Tests.Services;

/// <summary>
/// Unit tests for <see cref="TaskService"/>.
///
/// The repository is mocked so that every test is isolated to service behaviour only.
/// There is no database, no EF Core, no I/O — these tests are fast and deterministic.
///
/// What we verify:
///   1. The service correctly delegates to the repository and maps results to DTOs.
///   2. Business-rule exceptions are propagated before any persistence call is made.
///   3. Null is returned (not thrown) for missing resources on Get/Update.
/// </summary>
public class TaskServiceTests
{
    private readonly Mock<ITaskRepository> _repositoryMock = new();
    private readonly TaskService _sut;

    public TaskServiceTests()
    {
        _sut = new TaskService(_repositoryMock.Object);
    }

    // -------------------------------------------------------------------------
    // GetAllAsync
    // -------------------------------------------------------------------------

    [Fact]
    public async Task GetAllAsync_ReturnsMappedDtosForAllTasks()
    {
        // Arrange
        var tasks = new[]
        {
            TaskItem.Create("Task A", null,             TaskItemStatus.Todo,       null),
            TaskItem.Create("Task B", "Some description", TaskItemStatus.InProgress, null),
        };

        _repositoryMock.Setup(r => r.GetAllAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(tasks);

        // Act
        var result = (await _sut.GetAllAsync()).ToList();

        // Assert
        Assert.Equal(2, result.Count);
        Assert.Equal("Task A", result[0].Title);
        Assert.Equal("Task B", result[1].Title);
        Assert.Equal("Some description", result[1].Description);
    }

    // -------------------------------------------------------------------------
    // GetByIdAsync
    // -------------------------------------------------------------------------

    [Fact]
    public async Task GetByIdAsync_ExistingId_ReturnsMappedDto()
    {
        // Arrange
        var task = TaskItem.Create("Existing task", "Desc", TaskItemStatus.InProgress, null);
        _repositoryMock.Setup(r => r.GetByIdAsync(1, It.IsAny<CancellationToken>()))
            .ReturnsAsync(task);

        // Act
        var result = await _sut.GetByIdAsync(1);

        // Assert
        Assert.NotNull(result);
        Assert.Equal("Existing task", result.Title);
        Assert.Equal(TaskItemStatus.InProgress, result.Status);
    }

    [Fact]
    public async Task GetByIdAsync_NonExistentId_ReturnsNull()
    {
        _repositoryMock.Setup(r => r.GetByIdAsync(999, It.IsAny<CancellationToken>()))
            .ReturnsAsync((TaskItem?)null);

        var result = await _sut.GetByIdAsync(999);

        Assert.Null(result);
    }

    // -------------------------------------------------------------------------
    // CreateAsync — successful path
    // -------------------------------------------------------------------------

    [Fact]
    public async Task CreateAsync_ValidRequest_CallsAddAsyncAndReturnsMappedDto()
    {
        // Arrange
        var request = new CreateTaskRequest
        {
            Title = "Write unit tests",
            Description = "Cover all scenarios",
            Status = TaskItemStatus.InProgress,
            DueDate = new DateTime(2025, 12, 31, 0, 0, 0, DateTimeKind.Utc)
        };

        // Capture what the service passes to AddAsync and return it
        // so the DTO mapping has all the expected values.
        _repositoryMock
            .Setup(r => r.AddAsync(It.IsAny<TaskItem>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((TaskItem t, CancellationToken _) => t);

        // Act
        var result = await _sut.CreateAsync(request);

        // Assert — DTO is mapped correctly
        Assert.NotNull(result);
        Assert.Equal("Write unit tests", result.Title);
        Assert.Equal("Cover all scenarios", result.Description);
        Assert.Equal(TaskItemStatus.InProgress, result.Status);
        Assert.Equal(request.DueDate, result.DueDate);

        // Verify AddAsync was called exactly once
        _repositoryMock.Verify(
            r => r.AddAsync(It.IsAny<TaskItem>(), It.IsAny<CancellationToken>()),
            Times.Once);
    }

    // -------------------------------------------------------------------------
    // CreateAsync — business rule violation
    // -------------------------------------------------------------------------

    [Fact]
    public async Task CreateAsync_DoneStatus_WithWhitespaceTitle_ThrowsAndNeverCallsRepository()
    {
        // Arrange
        var request = new CreateTaskRequest { Title = "   ", Status = TaskItemStatus.Done };

        // Act & Assert — BusinessRuleException must propagate
        await Assert.ThrowsAsync<BusinessRuleException>(
            () => _sut.CreateAsync(request));

        // The exception is thrown by TaskItem.Create before AddAsync is ever reached.
        // This verifies the domain entity — not the service — owns the business rule.
        _repositoryMock.Verify(
            r => r.AddAsync(It.IsAny<TaskItem>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    // -------------------------------------------------------------------------
    // UpdateAsync — successful path
    // -------------------------------------------------------------------------

    [Fact]
    public async Task UpdateAsync_ExistingTask_ValidRequest_CallsUpdateAsyncAndReturnsMappedDto()
    {
        // Arrange
        var existingTask = TaskItem.Create("Draft blog post", null, TaskItemStatus.Todo, null);

        _repositoryMock.Setup(r => r.GetByIdAsync(1, It.IsAny<CancellationToken>()))
            .ReturnsAsync(existingTask);
        _repositoryMock.Setup(r => r.UpdateAsync(existingTask, It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        var request = new UpdateTaskRequest
        {
            Title = "Publish blog post",
            Description = "Add images before publishing",
            Status = TaskItemStatus.Done,
            DueDate = new DateTime(2025, 6, 1, 0, 0, 0, DateTimeKind.Utc)
        };

        // Act
        var result = await _sut.UpdateAsync(1, request);

        // Assert
        Assert.NotNull(result);
        Assert.Equal("Publish blog post", result.Title);
        Assert.Equal("Add images before publishing", result.Description);
        Assert.Equal(TaskItemStatus.Done, result.Status);

        _repositoryMock.Verify(
            r => r.UpdateAsync(existingTask, It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task UpdateAsync_NonExistentId_ReturnsNullWithoutCallingUpdate()
    {
        _repositoryMock.Setup(r => r.GetByIdAsync(999, It.IsAny<CancellationToken>()))
            .ReturnsAsync((TaskItem?)null);

        var result = await _sut.UpdateAsync(999, new UpdateTaskRequest
        {
            Title = "Irrelevant",
            Status = TaskItemStatus.Todo
        });

        Assert.Null(result);

        _repositoryMock.Verify(
            r => r.UpdateAsync(It.IsAny<TaskItem>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    // -------------------------------------------------------------------------
    // UpdateAsync — business rule violation
    // -------------------------------------------------------------------------

    [Fact]
    public async Task UpdateAsync_DoneStatus_WithWhitespaceTitle_ThrowsAndNeverCallsRepositoryUpdate()
    {
        // Arrange
        var existingTask = TaskItem.Create("Existing task", null, TaskItemStatus.Todo, null);

        _repositoryMock.Setup(r => r.GetByIdAsync(1, It.IsAny<CancellationToken>()))
            .ReturnsAsync(existingTask);

        var request = new UpdateTaskRequest { Title = "   ", Status = TaskItemStatus.Done };

        // Act & Assert
        await Assert.ThrowsAsync<BusinessRuleException>(
            () => _sut.UpdateAsync(1, request));

        // task.Update threw before the service could call _repository.UpdateAsync.
        _repositoryMock.Verify(
            r => r.UpdateAsync(It.IsAny<TaskItem>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    // -------------------------------------------------------------------------
    // DeleteAsync
    // -------------------------------------------------------------------------

    [Fact]
    public async Task DeleteAsync_ExistingTask_ReturnsTrueFromRepository()
    {
        _repositoryMock.Setup(r => r.DeleteAsync(1, It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        var result = await _sut.DeleteAsync(1);

        Assert.True(result);
        _repositoryMock.Verify(r => r.DeleteAsync(1, It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task DeleteAsync_NonExistentId_ReturnsFalseFromRepository()
    {
        _repositoryMock.Setup(r => r.DeleteAsync(999, It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);

        var result = await _sut.DeleteAsync(999);

        Assert.False(result);
    }
}
