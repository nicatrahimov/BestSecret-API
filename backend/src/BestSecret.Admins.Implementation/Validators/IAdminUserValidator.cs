namespace BestSecret.Admins.Implementation.Validators;

internal interface IAdminUserValidator
{
    /// <summary>Errors are keyed <c>username</c>. Empty when valid.</summary>
    IReadOnlyDictionary<string, string[]> ValidateUsername(string? username);

    /// <summary>Errors are keyed by <paramref name="key"/>. Empty when valid.</summary>
    IReadOnlyDictionary<string, string[]> ValidatePassword(string? password, string key);
}
