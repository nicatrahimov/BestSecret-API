namespace BestSecret.Admins.Implementation.Commands.Rows;

internal sealed record AdminCredentialRow(
    Guid Id, string Username, string PasswordHash, DateTime CreatedAt, DateTime? LastLoginAt, DateTime PasswordChangedAt);
