using BestSecret.Api.Features.Health;
using BestSecret.Sql.Queries;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using NSubstitute;

namespace BestSecret.Api.Tests.Health;

public sealed class HealthControllerTests
{
    private readonly IBestSecretSingleOrDefaultQuery<int> _query = Substitute.For<IBestSecretSingleOrDefaultQuery<int>>();
    private readonly ILogger<HealthController> _logger = Substitute.For<ILogger<HealthController>>();
    private readonly HealthController _controller;

    public HealthControllerTests()
    {
        _controller = new HealthController(_query, _logger);
    }

    [Fact]
    public async Task Healthy_database_gives_200_ok()
    {
        _query.QueryAsync("SELECT 1").Returns(1);

        var result = Assert.IsType<OkObjectResult>(await _controller.Get());

        Assert.Equal("{ status = ok, database = ok }", result.Value!.ToString());
        Assert.Equal(0, WarningCount());
    }

    [Fact]
    public async Task Failing_query_gives_503_degraded_and_logs_a_warning()
    {
        _query.QueryAsync(Arg.Any<string>(), Arg.Any<object?>()).Returns<Task<int>>(_ => throw new InvalidOperationException("db down"));
        _logger.IsEnabled(LogLevel.Warning).Returns(true);

        var result = Assert.IsType<ObjectResult>(await _controller.Get());

        Assert.Equal(503, result.StatusCode);
        Assert.Equal("{ status = degraded, database = unavailable }", result.Value!.ToString());
        Assert.Equal(1, WarningCount());
    }

    private int WarningCount() =>
        _logger.ReceivedCalls().Count(c => c.GetMethodInfo().Name == nameof(ILogger.Log) && (LogLevel)c.GetArguments()[0]! == LogLevel.Warning);
}
