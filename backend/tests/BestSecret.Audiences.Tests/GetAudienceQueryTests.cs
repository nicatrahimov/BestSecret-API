using System.Text.Json;
using BestSecret.Audiences.Implementation.Queries;
using BestSecret.Audiences.Models;
using BestSecret.Sql.Queries;
using NSubstitute;

namespace BestSecret.Audiences.Tests;

public sealed class GetAudienceQueryTests
{
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Queries_by_id_and_returns_the_database_result(bool exists)
    {
        var id = Guid.CreateVersion7();
        var row = exists ? new AudienceModel(id, "men", "Kişilər", "Men", "kisiler", "men", null, null, null, 3) : null;
        var sql = Substitute.For<IBestSecretSingleOrDefaultQuery<AudienceModel>>();
        sql.QueryAsync(Arg.Any<string>(), Arg.Any<object>()).Returns(row);
        var query = new GetAudienceQuery(sql);

        Assert.Same(row, await query.QueryAsync(id));
        var arguments = Assert.Single(sql.ReceivedCalls()).GetArguments();
        Assert.Contains("WHERE a.id = @id", Assert.IsType<string>(arguments[0]));
        Assert.Equal(id, JsonSerializer.SerializeToElement(arguments[1]).GetProperty("id").GetGuid());
    }
}
