using TaskTracker.Core.Entities;

namespace TaskTracker.Core.DTOs;

/// <summary>Request body for creating a new task.</summary>
public class CreateTaskRequest : ITaskRequest
{
    /// <summary>The task title. Required, max 100 characters.</summary>
    /// <example>Write unit tests</example>
    public string Title { get; set; } = string.Empty;

    /// <summary>Optional longer description of the task.</summary>
    /// <example>Cover validation failures and the Done business rule.</example>
    public string? Description { get; set; }

    /// <summary>Current status of the task.</summary>
    /// <example>InProgress</example>
    public TaskItemStatus Status { get; set; } = TaskItemStatus.Todo;

    /// <summary>Optional due date in UTC.</summary>
    /// <example>2025-12-31T00:00:00Z</example>
    public DateTime? DueDate { get; set; }
}
