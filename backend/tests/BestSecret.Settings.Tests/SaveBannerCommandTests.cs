using BestSecret.Settings.Exceptions;
using BestSecret.Settings.Implementation.Commands;
using BestSecret.Settings.Implementation.Validators;
using BestSecret.Settings.Models;
using BestSecret.Sql.Commands;
using NSubstitute;

namespace BestSecret.Settings.Tests;

public sealed class SaveBannerCommandTests
{
    private readonly IBestSecretCommand _sql = Substitute.For<IBestSecretCommand>();
    private readonly SaveBannerModel _model = new(0, false, null, null, null, null, null, null, null);

    [Fact]
    public async Task Creates_with_version_seven_id()
    {
        _sql.ExecuteAsync(Arg.Any<string>(), Arg.Any<object>()).Returns(1);
        var id = await new SaveBannerCommand(new BannerValidator(), _sql).ExecuteAsync(null, _model);
        Assert.Equal(7, id.Version);
    }

    [Fact]
    public async Task Updating_missing_banner_throws()
    {
        await Assert.ThrowsAsync<BannerNotFoundException>(() => new SaveBannerCommand(new BannerValidator(), _sql).ExecuteAsync(Guid.CreateVersion7(), _model));
    }
}
