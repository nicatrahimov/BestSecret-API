namespace BestSecret.Admins.Implementation.Passwords;

internal interface IAdminPasswordHasher
{
    string Hash(string password);

    bool Verify(string hash, string password);
}
