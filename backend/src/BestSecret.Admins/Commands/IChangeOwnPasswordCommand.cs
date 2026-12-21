namespace BestSecret.Admins.Commands;

public interface IChangeOwnPasswordCommand
{
    /// <summary>Throws validation (keys <c>currentPassword</c>, <c>newPassword</c>) or not found. Invalidates older sessions.</summary>
    Task<DateTime> ExecuteAsync(Guid adminId, string currentPassword, string newPassword);
}
