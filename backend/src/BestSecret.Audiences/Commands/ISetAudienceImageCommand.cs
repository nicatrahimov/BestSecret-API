namespace BestSecret.Audiences.Commands;

public interface ISetAudienceImageCommand
{
    Task<string> ExecuteAsync(Guid audienceId, Stream file);
}
