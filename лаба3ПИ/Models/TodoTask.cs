using System.Text.Json.Serialization;

namespace лаба3ПИ.Models;

public sealed class TodoTask
{
    [JsonConstructor]
    public TodoTask(Guid id, string title, string description, bool isCompleted, DateTime createdAt)
    {
        Id = id == Guid.Empty ? Guid.NewGuid() : id;
        Title = NormalizeTitle(title);
        Description = NormalizeDescription(description);
        IsCompleted = isCompleted;
        CreatedAt = createdAt == default ? DateTime.Now : createdAt;
    }

    public Guid Id { get; }

    public string Title { get; }

    public string Description { get; }

    public bool IsCompleted { get; }

    public DateTime CreatedAt { get; }

    public static TodoTask Create(string title, string description) =>
        new(Guid.NewGuid(), title, description, false, DateTime.Now);

    public TodoTask Update(string title, string description, bool isCompleted) =>
        new(Id, title, description, isCompleted, CreatedAt);

    public static string NormalizeTitle(string? title)
    {
        var normalized = (title ?? string.Empty).Trim();
        if (string.IsNullOrWhiteSpace(normalized))
        {
            throw new ArgumentException("Название обязательно.", nameof(title));
        }

        if (normalized.Length > 100)
        {
            throw new ArgumentException("Название не должно превышать 100 символов.", nameof(title));
        }

        return normalized;
    }

    public static string NormalizeDescription(string? description)
    {
        var normalized = (description ?? string.Empty).Trim();
        if (normalized.Length > 500)
        {
            throw new ArgumentException("Описание не должно превышать 500 символов.", nameof(description));
        }

        return normalized;
    }
}
