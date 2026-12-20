namespace BestSecret.Api.Infrastructure.Auth;

public interface ICurrentAdmin
{
    Guid Id { get; }

    string Username { get; }
}
