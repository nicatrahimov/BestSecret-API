namespace BestSecret.Admins.Commands;

public interface ISetAdminPasswordCommand
{
    /// <summary>Throws validation (key <c>password</c>) or not found. Invalidates the admin's older sessions.</summary>
    Task ExecuteAsync(Guid adminId, string newPassword);
}
