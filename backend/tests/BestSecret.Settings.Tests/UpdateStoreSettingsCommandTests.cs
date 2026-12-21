using System.Text.Json;
using BestSecret.Settings.Implementation.Commands;
using BestSecret.Settings.Implementation.Validators;
using BestSecret.Settings.Models;
using BestSecret.Sql.Commands;
using NSubstitute;

namespace BestSecret.Settings.Tests;

public sealed class UpdateStoreSettingsCommandTests
{
    private readonly IBestSecretCommand _sql = Substitute.For<IBestSecretCommand>();
    private readonly UpdateStoreSettingsModel _model = new("994703408434", " ", " ", " ", " ", " ", " ", " ");

    [Fact]
    public async Task Blank_optional_fields_become_null()
    {
        _sql.ExecuteAsync(Arg.Any<string>(), Arg.Any<object>()).Returns(1);
        var command = new UpdateStoreSettingsCommand(_sql, new StoreSettingsValidator());

        await command.ExecuteAsync(_model);

        var parameters = JsonSerializer.SerializeToElement(Assert.Single(_sql.ReceivedCalls()).GetArguments()[1]);
        Assert.Equal(JsonValueKind.Null, parameters.GetProperty("phoneDisplay").ValueKind);
        Assert.Equal(JsonValueKind.Null, parameters.GetProperty("email").ValueKind);
        Assert.Equal(JsonValueKind.Null, parameters.GetProperty("addressAz").ValueKind);
        Assert.Equal(JsonValueKind.Null, parameters.GetProperty("addressEn").ValueKind);
        Assert.Equal(JsonValueKind.Null, parameters.GetProperty("instagramUrl").ValueKind);
        Assert.Equal(JsonValueKind.Null, parameters.GetProperty("facebookUrl").ValueKind);
        Assert.Equal(JsonValueKind.Null, parameters.GetProperty("tiktokUrl").ValueKind);
    }
}
