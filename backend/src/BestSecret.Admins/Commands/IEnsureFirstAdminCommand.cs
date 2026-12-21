using BestSecret.Admins.Models;

namespace BestSecret.Admins.Commands;

public interface IEnsureFirstAdminCommand
{
    /// <summary>Creates the first admin when none exist. Throws <see cref="Exceptions.AdminValidationException"/> for invalid credentials.</summary>
    Task<FirstAdminResult> ExecuteAsync(string? username, string? password);
}
