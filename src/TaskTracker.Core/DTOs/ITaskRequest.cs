using TaskTracker.Core.Entities;

namespace TaskTracker.Core.DTOs;

/// <summary>Marker interface shared by Create and Update request DTOs.</summary>
public interface ITaskRequest
{
    string Title { get; }
    string? Description { get; }
    TaskItemStatus Status { get; }
    DateTime? DueDate { get; }
}
