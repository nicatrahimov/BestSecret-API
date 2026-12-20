using BestSecret.Api.Infrastructure.Errors;
using BestSecret.Common.Exceptions;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using NSubstitute;
using Npgsql;

namespace BestSecret.Api.Tests.Errors;

public sealed class BestSecretExceptionHandlerTests
{
    private sealed class TestValidationException(IReadOnlyDictionary<string, string[]> errors)
        : ValidationFailedException(errors, "invalid");

    private sealed class TestNotFoundException() : NotFoundException("Thing 1 was not found.");

    private sealed class TestConflictException(IReadOnlyDictionary<string, object?> extensions)
        : ConflictException("Category has products.", extensions);

    private readonly IProblemDetailsService _problemDetails = Substitute.For<IProblemDetailsService>();
    private readonly DefaultHttpContext _context = new();
    private ProblemDetailsContext? _written;

    public BestSecretExceptionHandlerTests()
    {
        _problemDetails.TryWriteAsync(Arg.Do<ProblemDetailsContext>(c => _written = c)).Returns(true);
    }

    private async Task<bool> HandleAsync(Exception exception) =>
        await new BestSecretExceptionHandler(_problemDetails)
            .TryHandleAsync(_context, exception, TestContext.Current.CancellationToken);

    [Fact]
    public async Task Validation_exception_becomes_400_with_errors()
    {
        var handled = await HandleAsync(new TestValidationException(new Dictionary<string, string[]> { ["nameAz"] = ["Required."] }));

        Assert.True(handled);
        Assert.Equal(400, _context.Response.StatusCode);
        var problem = Assert.IsType<ValidationProblemDetails>(_written!.ProblemDetails);
        Assert.Equal(400, problem.Status);
        Assert.Equal(["Required."], problem.Errors["nameAz"]);
    }

    [Fact]
    public async Task Not_found_becomes_404()
    {
        Assert.True(await HandleAsync(new TestNotFoundException()));

        Assert.Equal(404, _context.Response.StatusCode);
        Assert.Equal(404, _written!.ProblemDetails.Status);
        Assert.Equal("Thing 1 was not found.", _written.ProblemDetails.Detail);
    }

    [Fact]
    public async Task Conflict_becomes_409_with_extensions()
    {
        Assert.True(await HandleAsync(new TestConflictException(new Dictionary<string, object?> { ["productCount"] = 3 })));

        Assert.Equal(409, _context.Response.StatusCode);
        Assert.Equal(409, _written!.ProblemDetails.Status);
        Assert.Equal("Category has products.", _written.ProblemDetails.Detail);
        Assert.Equal(3, _written.ProblemDetails.Extensions["productCount"]);
    }

    [Fact]
    public async Task Unique_violation_becomes_409()
    {
        var exception = new PostgresException("duplicate key", "ERROR", "ERROR", PostgresErrorCodes.UniqueViolation);

        Assert.True(await HandleAsync(exception));

        Assert.Equal(409, _context.Response.StatusCode);
        Assert.Equal("A record with the same value already exists.", _written!.ProblemDetails.Detail);
    }

    [Fact]
    public async Task Other_postgres_errors_are_not_handled()
    {
        var exception = new PostgresException("fk", "ERROR", "ERROR", PostgresErrorCodes.ForeignKeyViolation);

        Assert.False(await HandleAsync(exception));
        Assert.Null(_written);
    }

    [Fact]
    public async Task Other_exceptions_are_not_handled()
    {
        Assert.False(await HandleAsync(new InvalidOperationException("boom")));
        Assert.Null(_written);
    }
}
