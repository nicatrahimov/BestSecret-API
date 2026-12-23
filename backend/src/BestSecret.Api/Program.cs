using BestSecret.Api;
using BestSecret.Api.Features.Import;
using DotNetEnv;
using DotNetEnv.Configuration;
using NLog;
using NLog.Web;

var logger = ServiceRegistrator.SetupLogging();

try
{
    if (args.FirstOrDefault() == "import")
    {
        if (args.Length is < 2 or > 3 || args[1].StartsWith('-') || (args.Length == 3 && args[2] != "--dry-run"))
        {
            Console.Error.WriteLine("Usage: import <catalog.json> [--dry-run]");
            Environment.ExitCode = 2;
            return;
        }

        using var cancellation = new CancellationTokenSource();
        ConsoleCancelEventHandler cancel = (_, eventArgs) =>
        {
            eventArgs.Cancel = true;
            cancellation.Cancel();
        };
        Console.CancelKeyPress += cancel;
        try
        {
            var builder = Host.CreateApplicationBuilder(new HostApplicationBuilderSettings
            {
                ContentRootPath = AppContext.BaseDirectory,
                EnvironmentName = Environment.GetEnvironmentVariable("DOTNET_ENVIRONMENT")
                    ?? Environment.GetEnvironmentVariable("ASPNETCORE_ENVIRONMENT")
            });
            if (builder.Environment.IsDevelopment())
            {
                builder.Configuration.AddDotNetEnv(".env", LoadOptions.TraversePath()).AddEnvironmentVariables();
            }
            builder.Services.AddCatalogImport();
            using var importHost = builder.Build();
            await using var scope = importHost.Services.CreateAsyncScope();
            var path = Path.GetFullPath(args[1]);
            var dryRun = args.Length == 3;
            var report = await scope.ServiceProvider.GetRequiredService<ICatalogImportCommand>().ExecuteAsync(path, dryRun, cancellation.Token);

            Console.WriteLine($"{(dryRun ? "Dry run" : "Import")}: {report.Created} new, {report.Updated} updated, {report.Inactive} inactive, {report.Errors} errors.");
            foreach (var item in report.Items.Where(item => item.Messages.Count > 0))
            {
                Console.WriteLine($"{item.Kind} '{item.Key}' ({item.Status}): {string.Join(" ", item.Messages)}");
            }
            if (!dryRun)
            {
                var reportPath = await scope.ServiceProvider.GetRequiredService<IImportFile>().WriteReportAsync(path, report, cancellation.Token);
                Console.WriteLine($"Report: {reportPath}");
            }
            Environment.ExitCode = report.Errors == 0 ? 0 : 1;
        }
        finally
        {
            Console.CancelKeyPress -= cancel;
        }
        return;
    }

    logger.LogInformation("Starting up");

    var host = Host.CreateDefaultBuilder(args)
        .ConfigureAppConfiguration((context, configuration) =>
        {
            if (context.HostingEnvironment.IsDevelopment())
            {
                configuration.AddDotNetEnv(".env", LoadOptions.TraversePath()).AddEnvironmentVariables().AddCommandLine(args);
            }
        })
        .ConfigureLogging(logging => logging.ClearProviders())
        .UseNLog()
        .ConfigureWebHostDefaults(webBuilder => webBuilder.UseStartup<Startup>())
        .Build();

    await host.RunAsync();
}
catch (Exception ex) when (ex is not HostAbortedException)
{
    logger.LogCritical(ex, args.FirstOrDefault() == "import" ? "Catalog import failed." : "Application start-up failed.");
    Environment.ExitCode = 1;
}
finally
{
    LogManager.Shutdown();
}

public partial class Program;
