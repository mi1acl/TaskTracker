using TaskTracker.Core.Exceptions;

namespace TaskTracker.Core.Entities;

/// <summary>
/// Domain entity representing a tracked task.
///
/// Business invariants are enforced through <see cref="Create"/> and <see cref="Update"/>,
/// ensuring the entity can never exist in an invalid state regardless of which caller
/// creates or modifies it. This removes the need for callers to remember to validate
/// business rules — the entity itself owns them.
/// </summary>
public sealed class TaskItem
{
    public int Id { get; private set; }
    public string Title { get; private set; } = string.Empty;
    public string? Description { get; private set; }
    public TaskItemStatus Status { get; private set; } = TaskItemStatus.Todo;
    public DateTime? DueDate { get; private set; }

    // Parameterless constructor required by EF Core for materialisation.
    // Private so that external code cannot create an uninitialised entity.
    private TaskItem() { }

    /// <summary>
    /// Factory method that creates a new <see cref="TaskItem"/> while enforcing all domain invariants.
    /// Prefer this over a public constructor so the invariants are always checked.
    /// </summary>
    public static TaskItem Create(
        string title,
        string? description,
        TaskItemStatus status,
        DateTime? dueDate)
    {
        var task = new TaskItem();
        task.Apply(title, description, status, dueDate);
        return task;
    }

    /// <summary>
    /// Updates all fields while re-enforcing domain invariants.
    /// </summary>
    public void Update(
        string title,
        string? description,
        TaskItemStatus status,
        DateTime? dueDate)
        => Apply(title, description, status, dueDate);

    // -------------------------------------------------------------------------
    // Private helpers
    // -------------------------------------------------------------------------

    private void Apply(string title, string? description, TaskItemStatus status, DateTime? dueDate)
    {
        EnforceBusinessRules(title, status);

        Title = title.Trim();
        Description = description?.Trim();
        Status = status;
        DueDate = dueDate;
    }

    /// <summary>
    /// Encapsulates all business rules for the entity.
    /// Throwing here means the rule is enforced at the domain level, not scattered
    /// across service or controller layers.
    /// </summary>
    private static void EnforceBusinessRules(string title, TaskItemStatus status)
    {
        if (status == TaskItemStatus.Done && string.IsNullOrWhiteSpace(title))
            throw new BusinessRuleException(
                "A task cannot be marked as Done if the Title is empty or whitespace.");
    }
}
