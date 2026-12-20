namespace BestSecret.Admins.Models;

public sealed record AdminSessionModel(Guid Id, string Username, DateTime PasswordChangedAt);
