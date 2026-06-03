namespace CreditAI.Application.Abstractions;

public interface IEarlyWarningBatchRunner
{
    Task<int> RunBatchAsync(CancellationToken ct);
}
