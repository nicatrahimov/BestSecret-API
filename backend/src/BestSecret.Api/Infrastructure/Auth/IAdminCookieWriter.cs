namespace BestSecret.Api.Infrastructure.Auth;

public interface IAdminCookieWriter
{
    void Write(HttpResponse response, string token);

    void Clear(HttpResponse response);
}
