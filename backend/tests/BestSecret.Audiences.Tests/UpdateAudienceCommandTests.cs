using System.Text.Json;
using BestSecret.Audiences.Implementation.Commands;
using BestSecret.Audiences.Implementation.Validators;
using BestSecret.Audiences.Models;
using BestSecret.Audiences.Exceptions;
using BestSecret.Sql.Commands;
using NSubstitute;

namespace BestSecret.Audiences.Tests;

public sealed class UpdateAudienceCommandTests
{
    private readonly IBestSecretCommand _sql = Substitute.For<IBestSecretCommand>();
    private readonly Guid _id = Guid.CreateVersion7();
    private readonly UpdateAudienceModel _model = new("Az", "En", " ", "\t");

    [Fact]
    public async Task Blank_optional_fields_become_null()
    {
        _sql.ExecuteAsync(Arg.Any<string>(), Arg.Any<object>()).Returns(1);
        var command = new UpdateAudienceCommand(_sql, new AudienceValidator());

        await command.ExecuteAsync(_id, _model);

        var parameters = JsonSerializer.SerializeToElement(Assert.Single(_sql.ReceivedCalls()).GetArguments()[1]);
        Assert.Equal(JsonValueKind.Null, parameters.GetProperty("taglineAz").ValueKind);
        Assert.Equal(JsonValueKind.Null, parameters.GetProperty("taglineEn").ValueKind);
    }

    [Fact]
    public async Task Unknown_audience_throws_not_found()
    {
        var command = new UpdateAudienceCommand(_sql, new AudienceValidator());

        await Assert.ThrowsAsync<AudienceNotFoundException>(() => command.ExecuteAsync(_id, _model));
    }
}
