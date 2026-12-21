using System.Collections.Immutable;
using System.Text.Json;
using BestSecret.Categories.Exceptions;
using BestSecret.Categories.Implementation.Commands;
using BestSecret.Categories.Implementation.Commands.Rows;
using BestSecret.Categories.Implementation.Validators;
using BestSecret.Categories.Models;
using BestSecret.Common.Implementation.Text;
using BestSecret.Sql.Transactions;
using NSubstitute;

namespace BestSecret.Categories.Tests.Commands;

public sealed class CreateCategoryCommandTests
{
    private readonly IBestSecretTransactionFactory _transactionFactory = Substitute.For<IBestSecretTransactionFactory>();
    private readonly IBestSecretTransaction _transaction = Substitute.For<IBestSecretTransaction>();
    private readonly CreateCategoryCommand _command;

    public CreateCategoryCommandTests()
    {
        _transactionFactory.BeginAsync().Returns(_transaction);
        _transaction.QueryAsync<SlugRow>(Arg.Any<string>(), Arg.Any<object?>()).Returns(ImmutableList<SlugRow>.Empty);
        _command = new CreateCategoryCommand(
            _transactionFactory, new CreateCategoryValidator(), new SlugGenerator(new SearchTextBuilder()));
    }

    private CreateCategoryModel Model(Guid? parentId = null, string nameAz = "Ətir", string nameEn = "Perfume", int? sortOrder = 4) =>
        new(parentId, nameAz, nameEn, sortOrder, true);

    private void TakeSlugs(params SlugRow[] rows) =>
        _transaction.QueryAsync<SlugRow>(Arg.Any<string>(), Arg.Any<object?>()).Returns(rows.ToImmutableList());

    private JsonElement InsertedParameters()
    {
        var call = _transaction.ReceivedCalls().Single(c => c.GetMethodInfo().Name == nameof(IBestSecretTransaction.ExecuteAsync));

        return JsonSerializer.SerializeToElement(call.GetArguments()[1]);
    }

    [Fact]
    public async Task Root_category_is_inserted_with_trimmed_names_and_generated_slugs_then_committed()
    {
        var id = await _command.ExecuteAsync(Model(nameAz: "  Kişi ətirləri ", nameEn: " Men's perfume  "));

        var inserted = InsertedParameters();
        Assert.Equal(id, inserted.GetProperty("id").GetGuid());
        Assert.Equal(JsonValueKind.Null, inserted.GetProperty("parentId").ValueKind);
        Assert.Equal(4, inserted.GetProperty("sortOrder").GetInt32());
        Assert.Equal("Kişi ətirləri", inserted.GetProperty("nameAz").GetString());
        Assert.Equal("Men's perfume", inserted.GetProperty("nameEn").GetString());
        Assert.Equal("kisi-etirleri", inserted.GetProperty("slugAz").GetString());
        Assert.Equal("mens-perfume", inserted.GetProperty("slugEn").GetString());
        Assert.True(inserted.GetProperty("isActive").GetBoolean());
        await _transaction.Received(1).CommitAsync();
    }

    [Fact]
    public async Task Slug_lookup_uses_the_generated_base_slugs()
    {
        await _command.ExecuteAsync(Model(nameAz: "Ətir", nameEn: "Perfume"));

        var call = _transaction.ReceivedCalls().Single(c => c.GetMethodInfo().Name == nameof(IBestSecretTransaction.QueryAsync));
        var parameters = JsonSerializer.SerializeToElement(call.GetArguments()[1]);
        Assert.Equal("etir", parameters.GetProperty("slugAz").GetString());
        Assert.Equal("perfume", parameters.GetProperty("slugEn").GetString());
    }

    [Fact]
    public async Task Existing_parent_without_a_parent_is_accepted()
    {
        var parentId = Guid.CreateVersion7();
        _transaction.QuerySingleOrDefaultAsync<ParentRow>(Arg.Any<string>(), Arg.Any<object?>()).Returns(new ParentRow(null));

        await _command.ExecuteAsync(Model(parentId));

        Assert.Equal(parentId, InsertedParameters().GetProperty("parentId").GetGuid());
        await _transaction.Received(1).CommitAsync();
    }

    [Fact]
    public async Task Missing_parent_is_rejected_without_writing()
    {
        _transaction.QuerySingleOrDefaultAsync<ParentRow>(Arg.Any<string>(), Arg.Any<object?>()).Returns((ParentRow?)null);

        var exception = await Assert.ThrowsAsync<CategoryValidationException>(() => _command.ExecuteAsync(Model(Guid.CreateVersion7())));

        Assert.Equal(["Parent category does not exist."], exception.Errors["parentId"]);
        await _transaction.DidNotReceive().ExecuteAsync(Arg.Any<string>(), Arg.Any<object?>());
        await _transaction.DidNotReceive().CommitAsync();
    }

    [Fact]
    public async Task Parent_that_has_a_parent_is_rejected_as_a_third_level()
    {
        _transaction.QuerySingleOrDefaultAsync<ParentRow>(Arg.Any<string>(), Arg.Any<object?>())
            .Returns(new ParentRow(Guid.CreateVersion7()));

        var exception = await Assert.ThrowsAsync<CategoryValidationException>(() => _command.ExecuteAsync(Model(Guid.CreateVersion7())));

        Assert.Equal(["Categories can be nested at most two levels deep."], exception.Errors["parentId"]);
        await _transaction.DidNotReceive().ExecuteAsync(Arg.Any<string>(), Arg.Any<object?>());
    }

    [Fact]
    public async Task Parent_is_not_looked_up_for_a_root_category()
    {
        await _command.ExecuteAsync(Model());

        await _transaction.DidNotReceive().QuerySingleOrDefaultAsync<ParentRow>(Arg.Any<string>(), Arg.Any<object?>());
    }

    [Fact]
    public async Task Name_and_parent_errors_are_thrown_together()
    {
        _transaction.QuerySingleOrDefaultAsync<ParentRow>(Arg.Any<string>(), Arg.Any<object?>()).Returns((ParentRow?)null);

        var exception = await Assert.ThrowsAsync<CategoryValidationException>(
            () => _command.ExecuteAsync(Model(Guid.CreateVersion7(), nameAz: "  ")));

        Assert.Equal(["nameAz", "parentId"], exception.Errors.Keys.Order());
        await _transaction.DidNotReceive().CommitAsync();
    }

    [Fact]
    public async Task Duplicate_name_gets_a_numbered_slug()
    {
        TakeSlugs(new SlugRow("perfumes", "perfumes"));

        await _command.ExecuteAsync(Model(nameAz: "Ətirlər", nameEn: "Perfumes"));

        var inserted = InsertedParameters();
        Assert.Equal("etirler", inserted.GetProperty("slugAz").GetString());
        Assert.Equal("perfumes-2", inserted.GetProperty("slugEn").GetString());
    }

    [Fact]
    public async Task Slug_is_unique_across_languages()
    {
        TakeSlugs(new SlugRow("azadliq", "libre"));

        await _command.ExecuteAsync(Model(nameAz: "Libre", nameEn: "Libre Intense"));

        Assert.Equal("libre-2", InsertedParameters().GetProperty("slugAz").GetString());
    }

    [Fact]
    public async Task English_slug_avoids_the_azerbaijani_slug_chosen_in_the_same_call()
    {
        TakeSlugs(new SlugRow("a", "a"));

        await _command.ExecuteAsync(Model(nameAz: "A", nameEn: "A 2"));

        var inserted = InsertedParameters();
        Assert.Equal("a-2", inserted.GetProperty("slugAz").GetString());
        Assert.Equal("a-2-2", inserted.GetProperty("slugEn").GetString());
    }

    [Fact]
    public async Task Identical_names_share_the_same_free_slug()
    {
        await _command.ExecuteAsync(Model(nameAz: "Parfum", nameEn: "Parfum"));

        var inserted = InsertedParameters();
        Assert.Equal("parfum", inserted.GetProperty("slugAz").GetString());
        Assert.Equal("parfum", inserted.GetProperty("slugEn").GetString());
    }

    [Fact]
    public async Task Explicit_sort_order_is_used_without_looking_up_siblings()
    {
        await _command.ExecuteAsync(Model(sortOrder: 9));

        Assert.Equal(9, InsertedParameters().GetProperty("sortOrder").GetInt32());
        await _transaction.DidNotReceive().QuerySingleOrDefaultAsync<int>(Arg.Any<string>(), Arg.Any<object?>());
    }

    [Fact]
    public async Task Null_sort_order_appends_after_the_last_sibling_of_the_parent()
    {
        var parentId = Guid.CreateVersion7();
        _transaction.QuerySingleOrDefaultAsync<ParentRow>(Arg.Any<string>(), Arg.Any<object?>()).Returns(new ParentRow(null));
        _transaction.QuerySingleOrDefaultAsync<int>(Arg.Any<string>(), Arg.Any<object?>()).Returns(5);

        await _command.ExecuteAsync(Model(parentId, sortOrder: null));

        Assert.Equal(5, InsertedParameters().GetProperty("sortOrder").GetInt32());
        var call = _transaction.ReceivedCalls().Single(c => c.GetMethodInfo().Name == nameof(IBestSecretTransaction.QuerySingleOrDefaultAsync)
            && c.GetMethodInfo().GetGenericArguments()[0] == typeof(int));
        Assert.Equal(parentId, JsonSerializer.SerializeToElement(call.GetArguments()[1]).GetProperty("parentId").GetGuid());
    }

    [Fact]
    public async Task Duplicate_azerbaijani_name_gets_a_numbered_slug()
    {
        TakeSlugs(new SlugRow("etirler", "perfumes"));

        await _command.ExecuteAsync(Model(nameAz: "Ətirlər", nameEn: "Fragrances"));

        var inserted = InsertedParameters();
        Assert.Equal("etirler-2", inserted.GetProperty("slugAz").GetString());
        Assert.Equal("fragrances", inserted.GetProperty("slugEn").GetString());
    }

    [Fact]
    public async Task Name_over_100_characters_is_rejected_without_writing()
    {
        var exception = await Assert.ThrowsAsync<CategoryValidationException>(
            () => _command.ExecuteAsync(Model(nameAz: new string('x', 101))));

        Assert.Equal(["Name must be at most 100 characters."], exception.Errors["nameAz"]);
        await _transaction.DidNotReceive().ExecuteAsync(Arg.Any<string>(), Arg.Any<object?>());
    }

    [Fact]
    public async Task Name_of_exactly_100_characters_is_accepted()
    {
        await _command.ExecuteAsync(Model(nameAz: new string('x', 100)));

        await _transaction.Received(1).CommitAsync();
    }

    [Fact]
    public async Task Null_model_is_rejected()
    {
        await Assert.ThrowsAsync<ArgumentNullException>(() => _command.ExecuteAsync(null!));
    }
}
