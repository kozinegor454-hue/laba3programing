using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Windows.Input;
using лаба3ПИ.Helpers;
using лаба3ПИ.Models;
using лаба3ПИ.Services;

namespace лаба3ПИ.ViewModels;

public sealed class MainViewModel : ObservableObject
{
    private readonly ITaskRepository repository;
    private readonly IDialogService dialogService;
    private readonly IDelayService delayService;
    private readonly ObservableCollection<TaskItemViewModel> allTasks = [];

    private TaskItemViewModel? selectedTask;
    private TaskFilter selectedFilter;
    private bool isBusy;
    private string busyMessage = string.Empty;
    private string statusMessage = "Загрузите или создайте первую задачу.";

    public MainViewModel(ITaskRepository repository, IDialogService dialogService, IDelayService delayService)
    {
        this.repository = repository;
        this.dialogService = dialogService;
        this.delayService = delayService;

        VisibleTasks = [];
        Editor = new TaskEditViewModel();
        Editor.PropertyChanged += OnEditorPropertyChanged;

        NewTaskCommand = new RelayCommand(StartNewTask, () => !IsBusy);
        SaveTaskCommand = new AsyncRelayCommand(SaveTaskAsync, CanSaveTask);
        DeleteSelectedTaskCommand = new AsyncRelayCommand(DeleteSelectedTaskAsync, () => SelectedTask is not null && !IsBusy);
        DeleteMarkedTasksCommand = new AsyncRelayCommand(DeleteMarkedTasksAsync, CanDeleteMarkedTasks);
        ToggleFilterCommand = new RelayCommand(SetFilter);

        Editor.LoadNew();
    }

    public ObservableCollection<TaskItemViewModel> VisibleTasks { get; }

    public TaskEditViewModel Editor { get; }

    public IEnumerable<TaskFilter> AvailableFilters { get; } = Enum.GetValues<TaskFilter>();

    public TaskItemViewModel? SelectedTask
    {
        get => selectedTask;
        set
        {
            if (SetProperty(ref selectedTask, value))
            {
                if (value is null)
                {
                    Editor.LoadNew();
                }
                else
                {
                    Editor.LoadFrom(value.Model);
                }

                RaiseCommandStates();
            }
        }
    }

    public TaskFilter SelectedFilter
    {
        get => selectedFilter;
        set
        {
            if (SetProperty(ref selectedFilter, value))
            {
                OnPropertyChanged(nameof(IsAllFilterSelected));
                OnPropertyChanged(nameof(IsActiveFilterSelected));
                OnPropertyChanged(nameof(IsCompletedFilterSelected));
                RefreshVisibleTasks();
            }
        }
    }

    public bool IsAllFilterSelected => SelectedFilter == TaskFilter.All;

    public bool IsActiveFilterSelected => SelectedFilter == TaskFilter.Active;

    public bool IsCompletedFilterSelected => SelectedFilter == TaskFilter.Completed;

    public bool IsBusy
    {
        get => isBusy;
        private set
        {
            if (SetProperty(ref isBusy, value))
            {
                RaiseCommandStates();
            }
        }
    }

    public string BusyMessage
    {
        get => busyMessage;
        private set => SetProperty(ref busyMessage, value);
    }

    public string StatusMessage
    {
        get => statusMessage;
        private set => SetProperty(ref statusMessage, value);
    }

    public int TotalCount => allTasks.Count;

    public int ActiveCount => allTasks.Count(task => !task.IsCompleted);

    public int CompletedCount => allTasks.Count(task => task.IsCompleted);

    public ICommand NewTaskCommand { get; }

    public AsyncRelayCommand SaveTaskCommand { get; }

    public AsyncRelayCommand DeleteSelectedTaskCommand { get; }

    public AsyncRelayCommand DeleteMarkedTasksCommand { get; }

    public ICommand ToggleFilterCommand { get; }

    public async Task InitializeAsync(CancellationToken cancellationToken = default)
    {
        var tasks = await repository.LoadAsync(cancellationToken);
        foreach (var task in tasks.OrderByDescending(task => task.CreatedAt))
        {
            AddTaskViewModel(task);
        }

        RefreshVisibleTasks();
        UpdateSummary();
        StatusMessage = allTasks.Count == 0
            ? "Список пока пуст. Создайте первую задачу."
            : $"Загружено задач: {allTasks.Count}.";
    }

    private void OnEditorPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName is nameof(TaskEditViewModel.Title)
            or nameof(TaskEditViewModel.Description)
            or nameof(TaskEditViewModel.IsCompleted)
            or nameof(TaskEditViewModel.HasValidationErrors))
        {
            RaiseCommandStates();
        }
    }

    private void AddTaskViewModel(TodoTask task)
    {
        var viewModel = new TaskItemViewModel(task);
        viewModel.PropertyChanged += OnTaskItemPropertyChanged;
        allTasks.Add(viewModel);
    }

    private void OnTaskItemPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(TaskItemViewModel.IsMarkedForDeletion))
        {
            RaiseCommandStates();
        }
    }

    private void SetFilter(object? parameter)
    {
        if (parameter is TaskFilter filter)
        {
            SelectedFilter = filter;
            return;
        }

        if (parameter is string filterName && Enum.TryParse<TaskFilter>(filterName, out var parsedFilter))
        {
            SelectedFilter = parsedFilter;
        }
    }

    private void StartNewTask()
    {
        SelectedTask = null;
        Editor.LoadNew();
        StatusMessage = "Режим добавления новой задачи.";
        RaiseCommandStates();
    }

    private bool CanSaveTask() =>
        !IsBusy
        && !Editor.HasValidationErrors
        && !string.IsNullOrWhiteSpace(Editor.Title);

    private bool CanDeleteMarkedTasks() => !IsBusy && allTasks.Any(task => task.IsMarkedForDeletion);

    private async Task SaveTaskAsync()
    {
        if (!Editor.Validate())
        {
            RaiseCommandStates();
            return;
        }

        await RunBusyOperationAsync("Сохраняем задачу...", async () =>
        {
            await delayService.SimulateAsync();

            if (Editor.IsEditingExisting && SelectedTask is not null)
            {
                var updatedTask = SelectedTask.Model.Update(Editor.Title, Editor.Description, Editor.IsCompleted);
                SelectedTask.Update(updatedTask);
                StatusMessage = $"Задача «{updatedTask.Title}» обновлена.";
            }
            else
            {
                var createdTask = TodoTask.Create(Editor.Title, Editor.Description);
                var createdViewModel = new TaskItemViewModel(createdTask);
                createdViewModel.PropertyChanged += OnTaskItemPropertyChanged;
                allTasks.Insert(0, createdViewModel);
                SelectedTask = createdViewModel;
                StatusMessage = $"Задача «{createdTask.Title}» добавлена.";
            }

            await PersistAsync();
            RefreshVisibleTasks();
            UpdateSummary();
        });
    }

    private async Task DeleteSelectedTaskAsync()
    {
        if (SelectedTask is null)
        {
            return;
        }

        var taskToDelete = SelectedTask;
        if (!dialogService.Confirm($"Удалить задачу «{taskToDelete.Title}»?", "Подтверждение удаления"))
        {
            return;
        }

        await RunBusyOperationAsync("Удаляем задачу...", async () =>
        {
            await delayService.SimulateAsync();

            allTasks.Remove(taskToDelete);
            taskToDelete.PropertyChanged -= OnTaskItemPropertyChanged;
            SelectedTask = null;

            await PersistAsync();
            RefreshVisibleTasks();
            UpdateSummary();
            StatusMessage = $"Задача «{taskToDelete.Title}» удалена.";
        });
    }

    private async Task DeleteMarkedTasksAsync()
    {
        var markedTasks = allTasks.Where(task => task.IsMarkedForDeletion).ToList();
        if (markedTasks.Count == 0)
        {
            return;
        }

        if (!dialogService.Confirm($"Удалить отмеченные задачи ({markedTasks.Count})?", "Массовое удаление"))
        {
            return;
        }

        await RunBusyOperationAsync("Удаляем отмеченные задачи...", async () =>
        {
            await delayService.SimulateAsync();

            foreach (var task in markedTasks)
            {
                task.PropertyChanged -= OnTaskItemPropertyChanged;
                allTasks.Remove(task);
            }

            if (SelectedTask is not null && markedTasks.Any(task => task.Id == SelectedTask.Id))
            {
                SelectedTask = null;
            }

            await PersistAsync();
            RefreshVisibleTasks();
            UpdateSummary();
            StatusMessage = $"Удалено задач: {markedTasks.Count}.";
        });
    }

    private async Task PersistAsync() =>
        await repository.SaveAsync(allTasks.Select(task => task.Model).ToList());

    private async Task RunBusyOperationAsync(string busyText, Func<Task> action)
    {
        IsBusy = true;
        BusyMessage = busyText;

        try
        {
            await action();
        }
        finally
        {
            BusyMessage = string.Empty;
            IsBusy = false;
        }
    }

    private void RefreshVisibleTasks()
    {
        VisibleTasks.Clear();

        var filteredTasks = selectedFilter switch
        {
            TaskFilter.Active => allTasks.Where(task => !task.IsCompleted),
            TaskFilter.Completed => allTasks.Where(task => task.IsCompleted),
            _ => allTasks
        };

        foreach (var task in filteredTasks)
        {
            VisibleTasks.Add(task);
        }
    }

    private void UpdateSummary()
    {
        OnPropertyChanged(nameof(TotalCount));
        OnPropertyChanged(nameof(ActiveCount));
        OnPropertyChanged(nameof(CompletedCount));
    }

    private void RaiseCommandStates()
    {
        (NewTaskCommand as RelayCommand)?.RaiseCanExecuteChanged();
        SaveTaskCommand.RaiseCanExecuteChanged();
        DeleteSelectedTaskCommand.RaiseCanExecuteChanged();
        DeleteMarkedTasksCommand.RaiseCanExecuteChanged();
    }
}
