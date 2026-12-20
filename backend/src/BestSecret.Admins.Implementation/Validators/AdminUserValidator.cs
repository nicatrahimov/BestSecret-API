using System.Text.RegularExpressions;

namespace BestSecret.Admins.Implementation.Validators;

internal sealed partial class AdminUserValidator : IAdminUserValidator
{
    private const int MinPasswordLength = 10;
    private const int MaxPasswordLength = 128;

    public IReadOnlyDictionary<string, string[]> ValidateUsername(string? username)
    {
        if (username is not null && UsernamePattern().IsMatch(username))
        {
            return new Dictionary<string, string[]>();
        }

        return new Dictionary<string, string[]>
        {
            ["username"] = ["Username must be 3–50 characters: letters, digits, '.', '_' or '-'."]
        };
    }

    public IReadOnlyDictionary<string, string[]> ValidatePassword(string? password, string key)
    {
        if (password is { Length: >= MinPasswordLength and <= MaxPasswordLength })
        {
            return new Dictionary<string, string[]>();
        }

        return new Dictionary<string, string[]> { [key] = ["Password must be 10–128 characters."] };
    }

    [GeneratedRegex(@"^[A-Za-z0-9._-]{3,50}\z")]
    private static partial Regex UsernamePattern();
}
