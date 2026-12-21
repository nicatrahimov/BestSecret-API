using BestSecret.Audiences.Models;

namespace BestSecret.Audiences.Commands;

public interface IUpdateAudienceCommand
{
    Task ExecuteAsync(Guid id, UpdateAudienceModel model);
}
