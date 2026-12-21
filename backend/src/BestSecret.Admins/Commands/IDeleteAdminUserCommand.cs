namespace BestSecret.Admins.Commands;

public interface IDeleteAdminUserCommand
{
    /// <summary>Throws not found for an unknown id and conflict when deleting oneself or the last admin.</summary>
    Task ExecuteAsync(Guid adminId, Guid currentAdminId);
}
