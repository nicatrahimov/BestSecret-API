namespace BestSecret.Configuration.Global;

public sealed record AdminConfiguration(string? Username, string? Password, int LoginAttemptsPerMinute);
