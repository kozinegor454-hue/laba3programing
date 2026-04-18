using лаба3ПИ.Helpers;
using лаба3ПИ.Models;

namespace лаба3ПИ.ViewModels;

public sealed class TaskEditViewModel : ObservableObject
{
    private string title = string.Empty;
    private string description = string.Empty;
    private bool isCompleted;
    private string validationMessage = "Заполните форму, чтобы создать первую задачу.";
    private bool isEditingExisting;
    private Guid? editingTaskId;

    public string Title
    {
        get => title;
        set
        {
            if (SetProperty(ref title, value))
            {
                Revalidate();
                OnPropertyChanged(nameof(TitleLength));
            }
        }
    }

    public string Description
    {
        get => description;
        set
        {
            if (SetProperty(ref description, value))
            {
                Revalidate();
                OnPropertyChanged(nameof(DescriptionLength));
            }
        }
    }

    public bool IsCompleted
    {
        get => isCompleted;
        set => SetProperty(ref isCompleted, value);
    }

    public bool IsEditingExisting
    {
        get => isEditingExisting;
        private set
        {
            if (SetProperty(ref isEditingExisting, value))
            {
                OnPropertyChanged(nameof(EditorTitle));
                OnPropertyChanged(nameof(SaveButtonText));
            }
        }
    }

    public Guid? EditingTaskId
    {
        get => editingTaskId;
        private set => SetProperty(ref editingTaskId, value);
    }

    public string EditorTitle => IsEditingExisting ? "Редактирование задачи" : "Новая задача";

    public string SaveButtonText => IsEditingExisting ? "Сохранить изменения" : "Добавить задачу";

    public string ValidationMessage
    {
        get => validationMessage;
        private set => SetProperty(ref validationMessage, value);
    }

    public bool HasValidationErrors { get; private set; }

    public int TitleLength => Title.Length;

    public int DescriptionLength => Description.Length;

    public void LoadNew()
    {
        EditingTaskId = null;
        IsEditingExisting = false;
        Title = string.Empty;
        Description = string.Empty;
        IsCompleted = false;
        Revalidate();
    }

    public void LoadFrom(TodoTask task)
    {
        EditingTaskId = task.Id;
        IsEditingExisting = true;
        Title = task.Title;
        Description = task.Description;
        IsCompleted = task.IsCompleted;
        Revalidate();
    }

    public bool Validate()
    {
        Revalidate();
        return !HasValidationErrors;
    }

    private void Revalidate()
    {
        try
        {
            TodoTask.NormalizeTitle(Title);
            TodoTask.NormalizeDescription(Description);
            ValidationMessage = IsEditingExisting
                ? "Можно сохранить изменения."
                : "Можно добавить новую задачу.";
            HasValidationErrors = false;
        }
        catch (ArgumentException exception)
        {
            ValidationMessage = exception.Message;
            HasValidationErrors = true;
        }

        OnPropertyChanged(nameof(HasValidationErrors));
    }
}
