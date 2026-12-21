namespace BestSecret.Admins.Models;

public sealed record AdminUserModel(Guid Id, string Username, DateTime CreatedAt, DateTime? LastLoginAt)
{
    public DateTime PasswordChangedAt { get; init; }
}
