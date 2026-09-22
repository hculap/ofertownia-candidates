using Dapper;
using Npgsql;

namespace Ofertownia.Candidates.Consents;

public sealed class ConsentsRepository(NpgsqlDataSource dataSource)
{
    /// <summary>
    /// Saved consents of the candidate. Returns <c>null</c> when the profile does not exist or is anonymized.
    /// </summary>
    public async Task<IReadOnlyList<ConsentRow>?> ListForActiveCandidateAsync(
        int candidateId, CancellationToken cancellationToken)
    {
        await using var connection = await dataSource.OpenConnectionAsync(cancellationToken);
        if (!await IsActiveAsync(connection, null, candidateId, lockRow: false, cancellationToken))
        {
            return null;
        }

        return await ListAsync(connection, null, candidateId, cancellationToken);
    }

    /// <summary>
    /// Sets one consent. Returns <c>null</c> when the profile does not exist or is anonymized.
    /// </summary>
    public async Task<ConsentChangeResult?> ChangeAsync(
        int candidateId, ConsentChange change, DateTimeOffset now, CancellationToken cancellationToken)
    {
        await using var connection = await dataSource.OpenConnectionAsync(cancellationToken);
        await using var transaction = await connection.BeginTransactionAsync(cancellationToken);
        if (!await IsActiveAsync(connection, transaction, candidateId, lockRow: true, cancellationToken))
        {
            return null;
        }

        var changed = await ApplyAsync(connection, transaction, candidateId, change, now, cancellationToken);
        if (changed)
        {
            await connection.ExecuteAsync(new CommandDefinition(
                "update candidates set last_activity_at = @now where id = @candidateId",
                new { candidateId, now },
                transaction,
                cancellationToken: cancellationToken));
        }

        var consents = await ListAsync(connection, transaction, candidateId, cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return new ConsentChangeResult(changed, consents);
    }

    /// <summary>
    /// Saves the new state and a history entry when the value differs from the current one
    /// (a type never set counts as not granted). Returns whether anything changed.
    /// </summary>
    internal static async Task<bool> ApplyAsync(
        NpgsqlConnection connection,
        NpgsqlTransaction transaction,
        int candidateId,
        ConsentChange change,
        DateTimeOffset now,
        CancellationToken cancellationToken)
    {
        var current = await connection.QuerySingleOrDefaultAsync<bool?>(new CommandDefinition(
            "select granted from consents where candidate_id = @candidateId and type = @Type",
            new { candidateId, change.Type },
            transaction,
            cancellationToken: cancellationToken));
        if ((current ?? false) == change.Granted)
        {
            return false;
        }

        await connection.ExecuteAsync(new CommandDefinition(
            """
            insert into consents (candidate_id, type, granted, changed_at)
            values (@candidateId, @Type, @Granted, @now)
            on conflict (candidate_id, type) do update set granted = excluded.granted, changed_at = excluded.changed_at;

            insert into consent_changes (candidate_id, type, granted, changed_at)
            values (@candidateId, @Type, @Granted, @now);
            """,
            new { candidateId, change.Type, change.Granted, now },
            transaction,
            cancellationToken: cancellationToken));
        return true;
    }

    /// <summary>Whether the profile exists and is not anonymized; with <paramref name="lockRow"/> the row stays locked until commit.</summary>
    private static async Task<bool> IsActiveAsync(
        NpgsqlConnection connection,
        NpgsqlTransaction? transaction,
        int candidateId,
        bool lockRow,
        CancellationToken cancellationToken)
    {
        var sql = "select id from candidates where id = @candidateId and anonymized_at is null";
        var id = await connection.QuerySingleOrDefaultAsync<int?>(new CommandDefinition(
            lockRow ? sql + " for update" : sql,
            new { candidateId },
            transaction,
            cancellationToken: cancellationToken));
        return id is not null;
    }

    private static async Task<IReadOnlyList<ConsentRow>> ListAsync(
        NpgsqlConnection connection, NpgsqlTransaction? transaction, int candidateId, CancellationToken cancellationToken)
    {
        var rows = await connection.QueryAsync<ConsentRow>(new CommandDefinition(
            "select type, granted, changed_at from consents where candidate_id = @candidateId",
            new { candidateId },
            transaction,
            cancellationToken: cancellationToken));
        return rows.AsList();
    }
}

public sealed record ConsentChangeResult(bool Changed, IReadOnlyList<ConsentRow> Consents);
