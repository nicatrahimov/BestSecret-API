using Microsoft.AspNetCore.Identity;

namespace BestSecret.Admins.Implementation.Passwords;

internal sealed class AdminPasswordHasher : IAdminPasswordHasher
{
    private readonly PasswordHasher<AdminPasswordSubject> _hasher = new();
    private readonly AdminPasswordSubject _subject = new();

    public string Hash(string password) => _hasher.HashPassword(_subject, password);

    public bool Verify(string hash, string password) =>
        _hasher.VerifyHashedPassword(_subject, hash, password)
            is PasswordVerificationResult.Success or PasswordVerificationResult.SuccessRehashNeeded;
}
