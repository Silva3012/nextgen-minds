using Npgsql;

namespace NextGenMinds.Evals;

/// <summary>
/// Reads <c>quests.QuestRatings</c> joined to the Quest title, in a read-only transaction, selecting only the columns of
/// <see cref="PilotRating"/>: the family, adult and child ids are never read.
/// </summary>
internal sealed class PostgresPilotRatingSource(string connectionString) : IPilotRatingSource
{
    private const string _sql = """
        SELECT r."RatedQuestId", q."Content" ->> 'title', r."Stars", r."Comment", r."UpdatedAt"
        FROM quests."QuestRatings" r
        LEFT JOIN quests."Quests" q ON q."Id" = r."RatedQuestId"
        ORDER BY r."RatedQuestId", r."UpdatedAt"
        """;

    public async Task<IReadOnlyList<PilotRating>> ReadAsync(CancellationToken cancellationToken)
    {
        await using var source = NpgsqlDataSource.Create(connectionString);
        await using var connection = await source.OpenConnectionAsync(cancellationToken);
        await using var transaction = await connection.BeginTransactionAsync(cancellationToken);
        await using (var readOnly = new NpgsqlCommand("SET TRANSACTION READ ONLY", connection, transaction))
        {
            await readOnly.ExecuteNonQueryAsync(cancellationToken);
        }

        var ratings = new List<PilotRating>();
        await using var command = new NpgsqlCommand(_sql, connection, transaction);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        while (await reader.ReadAsync(cancellationToken))
        {
            ratings.Add(new PilotRating(
                reader.GetGuid(0),
                reader.IsDBNull(1) ? null : reader.GetString(1),
                reader.GetInt32(2),
                reader.IsDBNull(3) ? null : reader.GetString(3),
                DateOnly.FromDateTime(reader.GetFieldValue<DateTimeOffset>(4).UtcDateTime)));
        }

        return ratings;
    }
}
