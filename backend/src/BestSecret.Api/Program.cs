using BestSecret.Api;
using NLog;
using NLog.Web;

var logger = ServiceRegistrator.SetupLogging();

try
{
    logger.LogInformation("Starting up");

    var host = Host.CreateDefaultBuilder(args)
        .ConfigureLogging(logging => logging.ClearProviders())
        .UseNLog()
        .ConfigureWebHostDefaults(webBuilder => webBuilder.UseStartup<Startup>())
        .Build();

    await host.RunAsync();
}
catch (Exception ex) when (ex is not HostAbortedException)
{
    logger.LogCritical(ex, "Application start-up failed. ");
    Environment.ExitCode = 1;
}
finally
{
    LogManager.Shutdown();
}

public partial class Program;
