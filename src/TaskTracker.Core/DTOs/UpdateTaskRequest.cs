using TaskTracker.Core.Entities;

namespace TaskTracker.Core.DTOs;

/// <summary>Request body for fully replacing an existing task (PUT semantics).</summary>
public class UpdateTaskRequest : ITaskRequest
{
    /// <summary>The task title. Required, max 100 characters.</summary>
    /// <example>Publish blog post</example>
    public string Title { get; set; } = string.Empty;

    /// <summary>Optional longer description of the task.</summary>
    /// <example>Add images and proof-read before publishing.</example>
    public string? Description { get; set; }

    /// <summary>Current status of the task.</summary>
    /// <example>Done</example>
    public TaskItemStatus Status { get; set; } = TaskItemStatus.Todo;

    /// <summary>Optional due date in UTC.</summary>
    /// <example>2025-06-01T00:00:00Z</example>
    public DateTime? DueDate { get; set; }
}
