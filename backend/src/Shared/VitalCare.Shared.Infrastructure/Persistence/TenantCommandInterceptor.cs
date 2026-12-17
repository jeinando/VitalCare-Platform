using System.Data.Common;
using Microsoft.EntityFrameworkCore.Diagnostics;
using VitalCare.Shared.Kernel;

namespace VitalCare.Shared.Infrastructure.Persistence;

/// <summary>
/// Sets the current provider as a transaction-local setting, which the row-level security
/// policies read (see <see cref="RowLevelSecurity"/>). SET LOCAL ends with its transaction, so a
/// pooled connection never carries one provider's id into another request.
/// <list type="bullet">
/// <item>In a transaction: one SET LOCAL when it starts. SaveChanges always opens one (<see cref="ModuleDbContext"/>).</item>
/// <item>Outside a transaction (queries, bulk updates): SET LOCAL in the same batch as the command.</item>
/// </list>
/// Writes cannot use the batch prefix: Npgsql reports rows affected per statement, and EF Core
/// would read the count of the SET instead of the count of its own statement.
/// </summary>
public sealed class TenantCommandInterceptor(ITenantContext tenantContext)
    : DbCommandInterceptor, IDbTransactionInterceptor
{
    public DbTransaction TransactionStarted(
        DbConnection connection, TransactionEndEventData eventData, DbTransaction result)
    {
        using var command = SetProviderCommand(connection, result);
        command?.ExecuteNonQuery();
        return result;
    }

    public async ValueTask<DbTransaction> TransactionStartedAsync(
        DbConnection connection,
        TransactionEndEventData eventData,
        DbTransaction result,
        CancellationToken cancellationToken = default)
    {
        await using var command = SetProviderCommand(connection, result);
        if (command is not null)
        {
            await command.ExecuteNonQueryAsync(cancellationToken);
        }

        return result;
    }

    public override InterceptionResult<DbDataReader> ReaderExecuting(
        DbCommand command, CommandEventData eventData, InterceptionResult<DbDataReader> result)
    {
        PrefixOutsideTransaction(command);
        return result;
    }

    public override ValueTask<InterceptionResult<DbDataReader>> ReaderExecutingAsync(
        DbCommand command,
        CommandEventData eventData,
        InterceptionResult<DbDataReader> result,
        CancellationToken cancellationToken = default)
    {
        PrefixOutsideTransaction(command);
        return ValueTask.FromResult(result);
    }

    public override InterceptionResult<int> NonQueryExecuting(
        DbCommand command, CommandEventData eventData, InterceptionResult<int> result)
    {
        PrefixOutsideTransaction(command);
        return result;
    }

    public override ValueTask<InterceptionResult<int>> NonQueryExecutingAsync(
        DbCommand command,
        CommandEventData eventData,
        InterceptionResult<int> result,
        CancellationToken cancellationToken = default)
    {
        PrefixOutsideTransaction(command);
        return ValueTask.FromResult(result);
    }

    public override InterceptionResult<object> ScalarExecuting(
        DbCommand command, CommandEventData eventData, InterceptionResult<object> result)
    {
        PrefixOutsideTransaction(command);
        return result;
    }

    public override ValueTask<InterceptionResult<object>> ScalarExecutingAsync(
        DbCommand command,
        CommandEventData eventData,
        InterceptionResult<object> result,
        CancellationToken cancellationToken = default)
    {
        PrefixOutsideTransaction(command);
        return ValueTask.FromResult(result);
    }

    private DbCommand? SetProviderCommand(DbConnection connection, DbTransaction transaction)
    {
        if (SetProviderSql() is not { } sql)
        {
            return null;
        }

        var command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = sql;
        return command;
    }

    private void PrefixOutsideTransaction(DbCommand command)
    {
        if (command.Transaction is null && SetProviderSql() is { } sql)
        {
            command.CommandText = $"{sql}\n{command.CommandText}";
        }
    }

    // SET takes no parameters. A Guid formatted as "D" is only hex digits and dashes, so it is safe to inline.
    private string? SetProviderSql() =>
        tenantContext.ProviderId is { } providerId
            ? $"SET LOCAL {RowLevelSecurity.ProviderSetting} = '{providerId:D}';"
            : null;
}
