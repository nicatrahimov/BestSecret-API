namespace BestSecret.Configuration.Global;

public sealed record GlobalConfiguration(
    DatabaseConfiguration Database,
    SiteConfiguration Site,
    ApiConfiguration Api,
    JwtConfiguration Jwt,
    AdminConfiguration Admin,
    StorageConfiguration Storage);
