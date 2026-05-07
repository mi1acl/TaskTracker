using TaskTracker.Core.DTOs;

namespace TaskTracker.Core.Interfaces;

public interface ITaskService
{
    Task<IEnumerable<TaskItemResponse>> GetAllAsync(CancellationToken cancellationToken = default);
    Task<TaskItemResponse?> GetByIdAsync(int id, CancellationToken cancellationToken = default);
    Task<TaskItemResponse> CreateAsync(CreateTaskRequest request, CancellationToken cancellationToken = default);
    Task<TaskItemResponse?> UpdateAsync(int id, UpdateTaskRequest request, CancellationToken cancellationToken = default);
    Task<bool> DeleteAsync(int id, CancellationToken cancellationToken = default);
}
