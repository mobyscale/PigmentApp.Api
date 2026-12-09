namespace PigmentApp.Api.Internal;

internal static class Polling
{
    public static async Task<T> UntilAsync<T>(
        Func<CancellationToken, Task<T>> getStatus,
        Func<T, bool> isFinished,
        TimeSpan interval,
        CancellationToken cancellationToken)
    {
        ArgumentOutOfRangeException.ThrowIfLessThanOrEqual(interval, TimeSpan.Zero, nameof(interval));

        while (true)
        {
            var status = await getStatus(cancellationToken).ConfigureAwait(false);
            if (isFinished(status))
            {
                return status;
            }

            await Task.Delay(interval, cancellationToken).ConfigureAwait(false);
        }
    }
}
