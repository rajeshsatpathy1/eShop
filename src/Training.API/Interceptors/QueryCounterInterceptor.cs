using Microsoft.EntityFrameworkCore.Diagnostics;
using System.Data.Common;

namespace eShop.Training.API.Interceptors;

/// <summary>
/// Scoped interceptor that counts the number of reader (SELECT) commands executed
/// within a single request. Reset via <see cref="Reset"/> at the start of each demo
/// and read via <see cref="QueryCount"/> at the end.
/// </summary>
public class QueryCounterInterceptor : DbCommandInterceptor
{
    private int _count;

    public int QueryCount => _count;

    public void Reset() => _count = 0;

    public override DbDataReader ReaderExecuted(
        DbCommand command,
        CommandExecutedEventData eventData,
        DbDataReader result)
    {
        Interlocked.Increment(ref _count);
        return base.ReaderExecuted(command, eventData, result);
    }

    public override ValueTask<DbDataReader> ReaderExecutedAsync(
        DbCommand command,
        CommandExecutedEventData eventData,
        DbDataReader result,
        CancellationToken cancellationToken = default)
    {
        Interlocked.Increment(ref _count);
        return base.ReaderExecutedAsync(command, eventData, result, cancellationToken);
    }
}
