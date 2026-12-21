using BestSecret.Admins.Models;

namespace BestSecret.Admins.Commands;

public interface ICreateAdminUserCommand
{
    /// <summary>Throws <see cref="Exceptions.AdminValidationException"/> for invalid or already taken usernames.</summary>
    Task<Guid> ExecuteAsync(CreateAdminUserModel model);
}
