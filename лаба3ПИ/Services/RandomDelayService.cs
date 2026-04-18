namespace лаба3ПИ.Services;

public sealed class RandomDelayService : IDelayService
{
    public Task SimulateAsync(CancellationToken cancellationToken = default) =>
        Task.Delay(Random.Shared.Next(500, 1001), cancellationToken);
}
