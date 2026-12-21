namespace BestSecret.Api.Infrastructure.Auth;

internal sealed class CurrentAdmin(IHttpContextAccessor httpContextAccessor) : ICurrentAdmin
{
    public Guid Id
    {
        get
        {
            var value = Principal.FindFirst("sub")?.Value;
            return Guid.TryParse(value, out var id)
                ? id
                : throw new InvalidOperationException("The authenticated principal has no valid 'sub' claim.");
        }
    }

    public string Username =>
        Principal.FindFirst("name")?.Value
        ?? throw new InvalidOperationException("The authenticated principal has no 'name' claim.");

    private System.Security.Claims.ClaimsPrincipal Principal
    {
        get
        {
            var user = httpContextAccessor.HttpContext?.User;
            return user?.Identity?.IsAuthenticated == true
                ? user
                : throw new InvalidOperationException("No admin is authenticated.");
        }
    }
}
