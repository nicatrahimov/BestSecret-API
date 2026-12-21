using BestSecret.Audiences.Commands;
using BestSecret.Audiences.Exceptions;
using BestSecret.Audiences.Implementation.Commands.Rows;
using BestSecret.Sql.Transactions;
using BestSecret.Storage;

namespace BestSecret.Audiences.Implementation.Commands;

internal sealed class SetAudienceImageCommand(
    IBestSecretTransactionFactory transactionFactory,
    IImageStore imageStore) : ISetAudienceImageCommand
{
    private const string CurrentSql = """
        SELECT a.image_key AS "ImageKey"
        FROM audiences a
        WHERE a.id = @id
        FOR UPDATE
        """;

    private const string UpdateSql = """
        UPDATE audiences
        SET image_key = @imageKey, updated_at = now()
        WHERE id = @id
        """;

    public async Task<string> ExecuteAsync(Guid audienceId, Stream file)
    {
        ArgumentNullException.ThrowIfNull(file);

        await using var transaction = await transactionFactory.BeginAsync();
        var current = await transaction.QuerySingleOrDefaultAsync<ImageKeyRow>(CurrentSql, new { id = audienceId })
            ?? throw new AudienceNotFoundException(audienceId);

        var saved = await imageStore.SaveAsync(file, $"audiences/{audienceId}");
        try
        {
            if (await transaction.ExecuteAsync(UpdateSql, new { id = audienceId, imageKey = saved.Key }) == 0)
            {
                throw new AudienceNotFoundException(audienceId);
            }

            await transaction.CommitAsync();
        }
        catch
        {
            await imageStore.DeleteAsync(saved.Key);
            throw;
        }

        if (current.ImageKey is { } previousKey)
        {
            await imageStore.DeleteAsync(previousKey);
        }

        return saved.Key;
    }
}
