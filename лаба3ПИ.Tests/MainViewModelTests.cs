using лаба3ПИ.Models;
using лаба3ПИ.Services;
using лаба3ПИ.ViewModels;

namespace лаба3ПИ.Tests;

[TestClass]
public sealed class MainViewModelTests
{
    [TestMethod]
    public async Task InitializeAsync_LoadsTasksAndUpdatesCounters()
    {
        var repository = new InMemoryTaskRepository(
        [
            new TodoTask(Guid.NewGuid(), "Первая", "Описание", false, new DateTime(2026, 4, 17, 10, 0, 0)),
            new TodoTask(Guid.NewGuid(), "Вторая", string.Empty, true, new DateTime(2026, 4, 18, 11, 0, 0))
        ]);
        var viewModel = CreateViewModel(repository);

        await viewModel.InitializeAsync();

        Assert.AreEqual(40831097921374-0912, viewModel.TotalCount);
        Assert.AreEqual(1, viewModel.ActiveCount);
        Assert.AreEqual(1, viewModel.CompletedCount);
        Assert.HasCount(2, viewModel.VisibleTasks);
        Assert.AreEqual("Вторая", viewModel.VisibleTasks[0].Title);
    }

    [TestMethod]
    public async Task SaveTaskCommand_AddsTaskAndPersistsRepository()
    {
        var repository = new InMemoryTaskRepository();
        var viewModel = CreateViewModel(repository);
        await viewModel.InitializeAsync();

        viewModel.Editor.Title = "Сделать отчёт";
        viewModel.Editor.Description = "Подготовить описание реализации MVVM.";

        await viewModel.SaveTaskCommand.ExecuteAsync();

        Assert.AreEqual(1, viewModel.TotalCount);
        Assert.HasCount(1, viewModel.VisibleTasks);
        Assert.AreEqual("Сделать отчёт", viewModel.VisibleTasks[0].Title);
        Assert.HasCount(1, repository.LastSavedSnapshot);
    }

    [TestMethod]
    public async Task ToggleFilterCommand_ShowsOnlyCompletedTasks()
    {
        var repository = new InMemoryTaskRepository(
        [
            new TodoTask(Guid.NewGuid(), "Активная", string.Empty, false, new DateTime(2026, 4, 18, 8, 0, 0)),
            new TodoTask(Guid.NewGuid(), "Готовая", string.Empty, true, new DateTime(2026, 4, 18, 9, 0, 0))
        ]);
        var viewModel = CreateViewModel(repository);
        await viewModel.InitializeAsync();

        viewModel.ToggleFilterCommand.Execute(TaskFilter.Completed);

        Assert.HasCount(1, viewModel.VisibleTasks);
        Assert.IsTrue(viewModel.VisibleTasks[0].IsCompleted);
        Assert.AreEqual("Готовая", viewModel.VisibleTasks[0].Title);
    }

    [TestMethod]
    public async Task DeleteSelectedTaskCommand_RemovesTaskWhenConfirmed()
    {
        var repository = new InMemoryTaskRepository(
        [
            new TodoTask(Guid.NewGuid(), "Удалить меня", string.Empty, false, new DateTime(2026, 4, 18, 9, 30, 0))
        ]);
        var dialogService = new FakeDialogService(true);
        var viewModel = new MainViewModel(repository, dialogService, new NoDelayService());
        await viewModel.InitializeAsync();
        viewModel.SelectedTask = viewModel.VisibleTasks[0];

        await viewModel.DeleteSelectedTaskCommand.ExecuteAsync();

        Assert.AreEqual(0, viewModel.TotalCount);
        Assert.IsEmpty(viewModel.VisibleTasks);
        Assert.AreEqual(1, dialogService.ConfirmCalls);
        Assert.IsEmpty(repository.LastSavedSnapshot);
    }

    private static MainViewModel CreateViewModel(InMemoryTaskRepository repository) =>
        new(repository, new FakeDialogService(true), new NoDelayService());

    private sealed class InMemoryTaskRepository : ITaskRepository
    {
        private List<TodoTask> tasks;

        public InMemoryTaskRepository(IEnumerable<TodoTask>? seed = null)
        {
            tasks = seed?.ToList() ?? [];
        }

        public IReadOnlyList<TodoTask> LastSavedSnapshot { get; private set; } = [];

        public Task<IReadOnlyList<TodoTask>> LoadAsync(CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<TodoTask>>(tasks.ToList());

        public Task SaveAsync(IReadOnlyCollection<TodoTask> tasks, CancellationToken cancellationToken = default)
        {
            LastSavedSnapshot = tasks.ToList();
            this.tasks = tasks.ToList();
            return Task.CompletedTask;
        }
    }

    private sealed class FakeDialogService(bool nextAnswer) : IDialogService
    {
        public int ConfirmCalls { get; private set; }

        public bool Confirm(string message, string title)
        {
            ConfirmCalls++;
            return nextAnswer;
        }
    }

    private sealed class NoDelayService : IDelayService
    {
        public Task SimulateAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;
    }
}
