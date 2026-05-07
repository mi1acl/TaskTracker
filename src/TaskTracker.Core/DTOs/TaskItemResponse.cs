using TaskTracker.Core.Entities;

namespace TaskTracker.Core.DTOs;

/// <summary>Represents a task as returned by the API.</summary>
public class TaskItemResponse
{
    /// <summary>Auto-assigned unique identifier.</summary>
    /// <example>1</example>
    public int Id { get; set; }

    /// <summary>The task title.</summary>
    /// <example>Write unit tests</example>
    public string Title { get; set; } = string.Empty;

    /// <summary>Optional longer description of the task.</summary>
    /// <example>Cover validation failures and the Done business rule.</example>
    public string? Description { get; set; }

    /// <summary>Current status of the task.</summary>
    /// <example>InProgress</example>
    public TaskItemStatus Status { get; set; }

    /// <summary>Optional due date in UTC.</summary>
    /// <example>2025-12-31T00:00:00Z</example>
    public DateTime? DueDate { get; set; }

    public static TaskItemResponse FromEntity(TaskItem task) => new()
    {
        Id = task.Id,
        Title = task.Title,
        Description = task.Description,
        Status = task.Status,
        DueDate = task.DueDate
    };
}
