using лаба3ПИ.Models;

namespace лаба3ПИ.Services;

public interface ITaskRepository
{
    Task<IReadOnlyList<TodoTask>> LoadAsync(CancellationToken cancellationToken = default);

    Task SaveAsync(IReadOnlyCollection<TodoTask> tasks, CancellationToken cancellationToken = default);
}
