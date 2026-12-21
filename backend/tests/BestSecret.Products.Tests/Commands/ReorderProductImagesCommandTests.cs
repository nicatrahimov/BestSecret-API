using System.Collections.Immutable;
using BestSecret.Products.Exceptions;
using BestSecret.Products.Implementation.Commands;
using BestSecret.Products.Models;
using BestSecret.Sql.Transactions;
using NSubstitute;

namespace BestSecret.Products.Tests.Commands;

public sealed class ReorderProductImagesCommandTests
{
    private const string UpdatePrefix = "UPDATE product_images";

    private readonly IBestSecretTransactionFactory _transactionFactory = Substitute.For<IBestSecretTransactionFactory>();
    private readonly IBestSecretTransaction _transaction = Substitute.For<IBestSecretTransaction>();
    private readonly Guid _productId = Guid.CreateVersion7();
    private readonly Guid _a = Guid.CreateVersion7();
    private readonly Guid _b = Guid.CreateVersion7();
    private readonly ReorderProductImagesCommand _command;

    public ReorderProductImagesCommandTests()
    {
        _transactionFactory.BeginAsync().Returns(_transaction);
        _transaction.QuerySingleOrDefaultAsync<Guid?>(Arg.Any<string>(), Arg.Any<object?>()).Returns(_productId);
        _transaction.QueryAsync<Guid>(Arg.Any<string>(), Arg.Any<object?>()).Returns(ImmutableList.Create(_a, _b));
        _command = new ReorderProductImagesCommand(_transactionFactory);
    }

    private async Task AssertImagesErrorAsync(ImmutableList<ProductImageOrderModel> images)
    {
        var exception = await Assert.ThrowsAsync<ProductValidationException>(() => _command.ExecuteAsync(_productId, images));

        Assert.Equal(
            ["The list must contain each of the product's images exactly once."],
            exception.Errors["images"]);
        await _transaction.DidNotReceive().ExecuteAsync(Arg.Any<string>(), Arg.Any<object?>());
        await _transaction.DidNotReceive().CommitAsync();
    }

    [Fact]
    public Task Missing_id_is_rejected() => AssertImagesErrorAsync([new(_a, null, null)]);

    [Fact]
    public Task Extra_id_is_rejected() => AssertImagesErrorAsync([new(_a, null, null), new(_b, null, null), new(Guid.CreateVersion7(), null, null)]);

    [Fact]
    public Task Duplicate_id_is_rejected() => AssertImagesErrorAsync([new(_a, null, null), new(_a, null, null)]);

    [Fact]
    public async Task Unknown_product_throws_not_found()
    {
        _transaction.QuerySingleOrDefaultAsync<Guid?>(Arg.Any<string>(), Arg.Any<object?>()).Returns((Guid?)null);

        await Assert.ThrowsAsync<ProductNotFoundException>(() => _command.ExecuteAsync(_productId, [new(_a, null, null)]));
    }

    [Fact]
    public async Task Writes_list_indexes_and_normalised_alts()
    {
        var captured = new List<(Guid Id, int SortOrder, string? AltAz, string? AltEn)>();
        await _transaction.ExecuteAsync(
            Arg.Is<string>(s => s.StartsWith(UpdatePrefix)),
            Arg.Do<object?>(p =>
            {
                var type = p!.GetType();
                captured.Add((
                    (Guid)type.GetProperty("id")!.GetValue(p)!,
                    (int)type.GetProperty("sortOrder")!.GetValue(p)!,
                    (string?)type.GetProperty("altAz")!.GetValue(p),
                    (string?)type.GetProperty("altEn")!.GetValue(p)));
            }));
        var longAlt = new string('x', 250);

        await _command.ExecuteAsync(_productId, [new(_b, "  front  ", "   "), new(_a, longAlt, null)]);

        Assert.Equal(
            [(_b, 0, "front", (string?)null), (_a, 1, new string('x', 200), (string?)null)],
            captured);
        await _transaction.Received(1).CommitAsync();
    }
}
