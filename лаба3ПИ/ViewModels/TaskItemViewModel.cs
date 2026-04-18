using лаба3ПИ.Helpers;
using лаба3ПИ.Models;

namespace лаба3ПИ.ViewModels;

public sealed class TaskItemViewModel : ObservableObject
{
    private bool isMarkedForDeletion;

    public TaskItemViewModel(TodoTask task)
    {
        Model = task;
    }

    public TodoTask Model { get; private set; }

    public Guid Id => Model.Id;

    public string Title => Model.Title;

    public string Description => Model.Description;

    public bool IsCompleted => Model.IsCompleted;

    public DateTime CreatedAt => Model.CreatedAt;

    public string CreatedAtText => CreatedAt.ToString("dd.MM.yyyy HH:mm");

    public string StatusText => IsCompleted ? "Выполнена" : "Активна";

    public bool HasDescription => !string.IsNullOrWhiteSpace(Description);

    public bool IsMarkedForDeletion
    {
        get => isMarkedForDeletion;
        set => SetProperty(ref isMarkedForDeletion, value);
    }

    public void Update(TodoTask task)
    {
        Model = task;
        OnPropertyChanged(nameof(Model));
        OnPropertyChanged(nameof(Title));
        OnPropertyChanged(nameof(Description));
        OnPropertyChanged(nameof(IsCompleted));
        OnPropertyChanged(nameof(CreatedAt));
        OnPropertyChanged(nameof(CreatedAtText));
        OnPropertyChanged(nameof(StatusText));
        OnPropertyChanged(nameof(HasDescription));
    }
}
