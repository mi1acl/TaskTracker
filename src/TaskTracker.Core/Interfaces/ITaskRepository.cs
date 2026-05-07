using TaskTracker.Core.Entities;

namespace TaskTracker.Core.Interfaces;

/// <summary>
/// Persistence abstraction for <see cref="TaskItem"/>.
///
/// Defined in Core so that the domain and application layers depend only on this
/// interface — never on EF Core or any infrastructure concern. The concrete
/// implementation lives in TaskTracker.Infrastructure.
/// </summary>
public interface ITaskRepository
{
    Task<IEnumerable<TaskItem>> GetAllAsync(CancellationToken cancellationToken = default);
    Task<TaskItem?> GetByIdAsync(int id, CancellationToken cancellationToken = default);
    Task<TaskItem> AddAsync(TaskItem task, CancellationToken cancellationToken = default);
    Task UpdateAsync(TaskItem task, CancellationToken cancellationToken = default);
    Task<bool> DeleteAsync(int id, CancellationToken cancellationToken = default);
}
