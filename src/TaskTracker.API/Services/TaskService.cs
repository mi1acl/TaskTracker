using TaskTracker.Core.DTOs;
using TaskTracker.Core.Entities;
using TaskTracker.Core.Interfaces;

namespace TaskTracker.API.Services;

/// <summary>
/// Application service that coordinates between the domain layer and the repository.
/// Business logic lives on the <see cref="TaskItem"/> entity — the service only
/// orchestrates: fetch, mutate via domain method, persist, and map to a response DTO.
/// </summary>
public sealed class TaskService : ITaskService
{
    private readonly ITaskRepository _repository;

    public TaskService(ITaskRepository repository) => _repository = repository;

    public async Task<IEnumerable<TaskItemResponse>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        var tasks = await _repository.GetAllAsync(cancellationToken);
        return tasks.Select(TaskItemResponse.FromEntity);
    }

    public async Task<TaskItemResponse?> GetByIdAsync(int id, CancellationToken cancellationToken = default)
    {
        var task = await _repository.GetByIdAsync(id, cancellationToken);
        return task is null ? null : TaskItemResponse.FromEntity(task);
    }

    public async Task<TaskItemResponse> CreateAsync(
        CreateTaskRequest request,
        CancellationToken cancellationToken = default)
    {
        // TaskItem.Create enforces the business rule (Done + empty title → throws).
        // No try/catch needed here — BusinessRuleException bubbles to GlobalExceptionHandler.
        var task = TaskItem.Create(
            request.Title,
            request.Description,
            request.Status,
            request.DueDate);

        await _repository.AddAsync(task, cancellationToken);
        return TaskItemResponse.FromEntity(task);
    }

    public async Task<TaskItemResponse?> UpdateAsync(
        int id,
        UpdateTaskRequest request,
        CancellationToken cancellationToken = default)
    {
        var task = await _repository.GetByIdAsync(id, cancellationToken);
        if (task is null) return null;

        // task.Update enforces the same business rule.
        task.Update(
            request.Title,
            request.Description,
            request.Status,
            request.DueDate);

        await _repository.UpdateAsync(task, cancellationToken);
        return TaskItemResponse.FromEntity(task);
    }

    public Task<bool> DeleteAsync(int id, CancellationToken cancellationToken = default)
        => _repository.DeleteAsync(id, cancellationToken);
}
