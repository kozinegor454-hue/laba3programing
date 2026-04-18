using System.IO;
using System.Text.Json;
using лаба3ПИ.Models;

namespace лаба3ПИ.Services;

public sealed class JsonTaskRepository : ITaskRepository
{
    private static readonly JsonSerializerOptions SerializerOptions = new()
    {
        WriteIndented = true
    };

    private readonly string filePath;

    public JsonTaskRepository()
    {
        var appDirectory = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "лаба3ПИ");
        filePath = Path.Combine(appDirectory, "tasks.json");
    }

    public async Task<IReadOnlyList<TodoTask>> LoadAsync(CancellationToken cancellationToken = default)
    {
        if (!File.Exists(filePath))
        {
            return [];
        }

        try
        {
            await using var stream = File.OpenRead(filePath);
            var tasks = await JsonSerializer.DeserializeAsync<List<TodoTask>>(stream, SerializerOptions, cancellationToken);
            return tasks ?? [];
        }
        catch (JsonException)
        {
            return [];
        }
        catch (IOException)
        {
            return [];
        }
    }

    public async Task SaveAsync(IReadOnlyCollection<TodoTask> tasks, CancellationToken cancellationToken = default)
    {
        var directoryPath = Path.GetDirectoryName(filePath)!;
        Directory.CreateDirectory(directoryPath);

        await using var stream = File.Create(filePath);
        await JsonSerializer.SerializeAsync(stream, tasks, SerializerOptions, cancellationToken);
    }
}
