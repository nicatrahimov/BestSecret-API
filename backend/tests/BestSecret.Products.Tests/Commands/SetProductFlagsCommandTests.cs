using System.Collections.Immutable;
using System.Text.Json;
using BestSecret.Products.Exceptions;
using BestSecret.Products.Implementation.Commands;
using BestSecret.Products.Implementation.Commands.Rows;
using BestSecret.Products.Implementation.Validators;
using BestSecret.Products.Models;
using BestSecret.Sql.Transactions;
using NSubstitute;

namespace BestSecret.Products.Tests.Commands;

public sealed class SetProductFlagsCommandTests
{
    private readonly IBestSecretTransactionFactory _transactionFactory = Substitute.For<IBestSecretTransactionFactory>();
    private readonly IBestSecretTransaction _transaction = Substitute.For<IBestSecretTransaction>();
    private readonly Guid _id = Guid.CreateVersion7();
    private readonly SetProductFlagsCommand _command;

    public SetProductFlagsCommandTests()
    {
        _transactionFactory.BeginAsync().Returns(_transaction);
        _command = new SetProductFlagsCommand(_transactionFactory, new ActiveProductRules());
    }

    private void Stored(string nameAz = "Ad", string nameEn = "Name", int categories = 1, int audiences = 1, bool hasDefaultVariant = true) =>
        _transaction.QuerySingleOrDefaultAsync<ProductFlagsRow>(Arg.Any<string>(), Arg.Any<object?>())
            .Returns(new ProductFlagsRow(nameAz, nameEn, categories, audiences, hasDefaultVariant));

    private List<JsonElement> Updates() =>
        _transaction.ReceivedCalls()
            .Where(c => c.GetMethodInfo().Name == nameof(IBestSecretTransaction.ExecuteAsync))
            .Select(c => JsonSerializer.SerializeToElement(c.GetArguments()[1]))
            .ToList();

    private async Task<ProductValidationException> RejectedAsync(ProductFlagsModel flags)
    {
        var exception = await Assert.ThrowsAsync<ProductValidationException>(() => _command.ExecuteAsync(_id, flags));
        await _transaction.DidNotReceive().CommitAsync();
        await _transaction.DidNotReceive().ExecuteAsync(Arg.Any<string>(), Arg.Any<object?>());

        return exception;
    }

    [Fact]
    public async Task Unknown_product_throws_not_found()
    {
        _transaction.QuerySingleOrDefaultAsync<ProductFlagsRow>(Arg.Any<string>(), Arg.Any<object?>())
            .Returns((ProductFlagsRow?)null);

        var exception = await Assert.ThrowsAsync<ProductNotFoundException>(
            () => _command.ExecuteAsync(_id, new ProductFlagsModel(null, true, null, null)));

        Assert.Equal(_id, exception.ProductId);
        await _transaction.DidNotReceive().ExecuteAsync(Arg.Any<string>(), Arg.Any<object?>());
    }

    [Fact]
    public async Task Null_fields_are_passed_as_null_so_they_stay_unchanged()
    {
        Stored();

        await _command.ExecuteAsync(_id, new ProductFlagsModel(null, true, null, false));

        var parameters = Assert.Single(Updates());
        Assert.Equal(JsonValueKind.Null, parameters.GetProperty("isActive").ValueKind);
        Assert.True(parameters.GetProperty("isFeatured").GetBoolean());
        Assert.Equal(JsonValueKind.Null, parameters.GetProperty("isBestSeller").ValueKind);
        Assert.False(parameters.GetProperty("isNew").GetBoolean());
        Assert.Equal(_id, parameters.GetProperty("id").GetGuid());
        await _transaction.Received(1).CommitAsync();
    }

    [Fact]
    public async Task All_null_flags_write_nothing_for_an_existing_product()
    {
        Stored();

        await _command.ExecuteAsync(_id, new ProductFlagsModel(null, null, null, null));

        await _transaction.DidNotReceive().ExecuteAsync(Arg.Any<string>(), Arg.Any<object?>());
    }

    [Fact]
    public async Task Activating_a_complete_product_works()
    {
        Stored();

        await _command.ExecuteAsync(_id, new ProductFlagsModel(true, null, null, null));

        Assert.True(Assert.Single(Updates()).GetProperty("isActive").GetBoolean());
        await _transaction.Received(1).CommitAsync();
    }

    [Fact]
    public async Task Activating_an_imported_draft_without_a_priced_variant_is_rejected()
    {
        Stored(hasDefaultVariant: false);

        var exception = await RejectedAsync(new ProductFlagsModel(true, null, null, null));

        Assert.Equal(["An active product needs a priced variant."], exception.Errors["variants"]);
    }

    [Fact]
    public async Task Activating_a_draft_with_empty_nameEn_gives_the_nameEn_error()
    {
        Stored(nameEn: "");

        var exception = await RejectedAsync(new ProductFlagsModel(true, null, null, null));

        Assert.Equal(["nameEn"], exception.Errors.Keys);
        Assert.Equal(["An active product needs both names."], exception.Errors["nameEn"]);
    }

    [Fact]
    public async Task Activating_a_draft_with_no_categories_gives_the_categoryIds_error()
    {
        Stored(categories: 0);

        var exception = await RejectedAsync(new ProductFlagsModel(true, null, null, null));

        Assert.Equal(["An active product needs at least one category."], exception.Errors["categoryIds"]);
    }

    [Fact]
    public async Task Activating_a_draft_with_no_audiences_gives_the_audienceIds_error()
    {
        Stored(audiences: 0);

        var exception = await RejectedAsync(new ProductFlagsModel(true, null, null, null));

        Assert.Equal(["An active product needs at least one audience."], exception.Errors["audienceIds"]);
    }

    [Fact]
    public async Task Deactivating_never_validates()
    {
        Stored(nameAz: "", nameEn: "", categories: 0, audiences: 0);

        await _command.ExecuteAsync(_id, new ProductFlagsModel(false, null, null, null));

        Assert.False(Assert.Single(Updates()).GetProperty("isActive").GetBoolean());
    }

    [Fact]
    public async Task Other_flags_do_not_validate_a_draft()
    {
        Stored(nameEn: "", categories: 0);

        await _command.ExecuteAsync(_id, new ProductFlagsModel(null, true, true, true));

        Assert.Single(Updates());
    }
}
