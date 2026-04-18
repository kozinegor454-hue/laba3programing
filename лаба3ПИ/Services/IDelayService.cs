namespace лаба3ПИ.Services;

public interface IDelayService
{
    Task SimulateAsync(CancellationToken cancellationToken = default);
}
