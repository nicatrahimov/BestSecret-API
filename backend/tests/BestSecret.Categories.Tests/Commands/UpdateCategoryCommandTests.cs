using BestSecret.Logging;
using System.Collections.Immutable;
using System.Text.Json;
using BestSecret.Categories.Exceptions;
using BestSecret.Categories.Implementation.Commands;
using BestSecret.Categories.Implementation.Commands.Rows;
using BestSecret.Categories.Implementation.Validators;
using BestSecret.Categories.Models;
using BestSecret.Products.Commands;
using BestSecret.Sql.Transactions;
using NSubstitute;

namespace BestSecret.Categories.Tests.Commands;

public sealed class UpdateCategoryCommandTests
{
    private readonly Guid _id = Guid.CreateVersion7();
    private readonly IBestSecretTransactionFactory _transactionFactory = Substitute.For<IBestSecretTransactionFactory>();
    private readonly IBestSecretTransaction _transaction = Substitute.For<IBestSecretTransaction>();
    private readonly IRebuildProductSearchTextCommand _rebuild = Substitute.For<IRebuildProductSearchTextCommand>();
    private readonly UpdateCategoryCommand _command;

    public UpdateCategoryCommandTests()
    {
        _transactionFactory.BeginAsync().Returns(_transaction);
        _transaction.QuerySingleOrDefaultAsync<CurrentCategoryRow>(Arg.Any<string>(), Arg.Any<object?>())
            .Returns(new CurrentCategoryRow(null, "Ətir", "Perfume"));
        _transaction.QueryAsync<SlugRow>(Arg.Any<string>(), Arg.Any<object?>()).Returns(ImmutableList<SlugRow>.Empty);
        _command = new UpdateCategoryCommand(
            _transactionFactory, new UpdateCategoryValidator(new CreateCategoryValidator()), _rebuild, Substitute.For<IBestSecretLogger>());
    }

    private UpdateCategoryModel Model(
        Guid? parentId = null, string nameAz = "Ətir", string nameEn = "Perfume", string slugAz = "etir", string slugEn = "perfume") =>
        new(parentId, nameAz, nameEn, slugAz, slugEn, false);

    private void CurrentIs(Guid? parentId, string nameAz = "Ətir", string nameEn = "Perfume") =>
        _transaction.QuerySingleOrDefaultAsync<CurrentCategoryRow>(Arg.Any<string>(), Arg.Any<object?>())
            .Returns(new CurrentCategoryRow(parentId, nameAz, nameEn));

    private void ParentIs(Guid? grandParentId) =>
        _transaction.QuerySingleOrDefaultAsync<ParentRow>(Arg.Any<string>(), Arg.Any<object?>()).Returns(new ParentRow(grandParentId));

    private JsonElement UpdateParameters()
    {
        var call = _transaction.ReceivedCalls().Single(c => c.GetMethodInfo().Name == nameof(IBestSecretTransaction.ExecuteAsync));

        return JsonSerializer.SerializeToElement(call.GetArguments()[1]);
    }

    private async Task<CategoryValidationException> RejectedAsync(UpdateCategoryModel model)
    {
        var exception = await Assert.ThrowsAsync<CategoryValidationException>(() => _command.ExecuteAsync(_id, model));
        await _transaction.DidNotReceive().ExecuteAsync(Arg.Any<string>(), Arg.Any<object?>());
        await _transaction.DidNotReceive().CommitAsync();
        await _rebuild.DidNotReceive().ExecuteAsync(Arg.Any<Guid>());

        return exception;
    }

    [Fact]
    public async Task Unknown_id_throws_not_found_without_writing()
    {
        _transaction.QuerySingleOrDefaultAsync<CurrentCategoryRow>(Arg.Any<string>(), Arg.Any<object?>()).Returns((CurrentCategoryRow?)null);

        var exception = await Assert.ThrowsAsync<CategoryNotFoundException>(() => _command.ExecuteAsync(_id, Model()));

        Assert.Equal(_id, exception.CategoryId);
        await _transaction.DidNotReceive().ExecuteAsync(Arg.Any<string>(), Arg.Any<object?>());
        await _transaction.DidNotReceive().CommitAsync();
    }

    [Fact]
    public async Task Name_errors_are_reported_under_their_keys()
    {
        var exception = await RejectedAsync(Model(nameAz: " ", nameEn: new string('x', 101)));

        Assert.Equal(["Name is required."], exception.Errors["nameAz"]);
        Assert.Equal(["Name must be at most 100 characters."], exception.Errors["nameEn"]);
    }

    [Fact]
    public async Task Malformed_slug_is_reported_under_its_key()
    {
        var exception = await RejectedAsync(Model(slugAz: "Not A Slug"));

        Assert.Contains("slugAz", exception.Errors.Keys);
        Assert.DoesNotContain("slugEn", exception.Errors.Keys);
    }

    [Fact]
    public async Task Slug_used_by_another_category_in_either_column_is_rejected()
    {
        _transaction.QueryAsync<SlugRow>(Arg.Any<string>(), Arg.Any<object?>())
            .Returns(ImmutableList.Create(new SlugRow("other", "etir"), new SlugRow("x", "perfume")));

        var exception = await RejectedAsync(Model());

        Assert.Equal(["This slug is already used."], exception.Errors["slugAz"]);
        Assert.Equal(["This slug is already used."], exception.Errors["slugEn"]);
    }

    [Fact]
    public async Task Only_the_taken_slug_is_reported()
    {
        _transaction.QueryAsync<SlugRow>(Arg.Any<string>(), Arg.Any<object?>()).Returns(ImmutableList.Create(new SlugRow("etir", "z")));

        var exception = await RejectedAsync(Model());

        Assert.Equal(["slugAz"], exception.Errors.Keys);
    }

    [Fact]
    public async Task Slug_lookup_excludes_the_category_itself()
    {
        await _command.ExecuteAsync(_id, Model());

        var call = _transaction.ReceivedCalls().Single(c => c.GetMethodInfo().Name == nameof(IBestSecretTransaction.QueryAsync));
        var parameters = JsonSerializer.SerializeToElement(call.GetArguments()[1]);
        Assert.Equal(_id, parameters.GetProperty("id").GetGuid());
        Assert.Equal("etir", parameters.GetProperty("slugAz").GetString());
        Assert.Equal("perfume", parameters.GetProperty("slugEn").GetString());
    }

    [Fact]
    public async Task Unknown_parent_is_rejected()
    {
        _transaction.QuerySingleOrDefaultAsync<ParentRow>(Arg.Any<string>(), Arg.Any<object?>()).Returns((ParentRow?)null);

        var exception = await RejectedAsync(Model(Guid.CreateVersion7()));

        Assert.Equal(["Parent category does not exist."], exception.Errors["parentId"]);
    }

    [Fact]
    public async Task Parent_that_is_the_category_itself_is_rejected()
    {
        ParentIs(null);

        var exception = await RejectedAsync(Model(_id));

        Assert.Equal(["Categories can be at most two levels deep."], exception.Errors["parentId"]);
    }

    [Fact]
    public async Task Parent_that_is_its_own_child_is_rejected()
    {
        ParentIs(_id);

        var exception = await RejectedAsync(Model(Guid.CreateVersion7()));

        Assert.Equal(["Categories can be at most two levels deep."], exception.Errors["parentId"]);
    }

    [Fact]
    public async Task Parent_that_has_a_parent_is_rejected()
    {
        ParentIs(Guid.CreateVersion7());

        var exception = await RejectedAsync(Model(Guid.CreateVersion7()));

        Assert.Equal(["Categories can be at most two levels deep."], exception.Errors["parentId"]);
    }

    [Fact]
    public async Task Category_with_children_cannot_get_a_parent()
    {
        ParentIs(null);
        _transaction.QuerySingleOrDefaultAsync<bool>(Arg.Any<string>(), Arg.Any<object?>()).Returns(true);

        var exception = await RejectedAsync(Model(Guid.CreateVersion7()));

        Assert.Equal(["A category with subcategories cannot become a subcategory."], exception.Errors["parentId"]);
    }

    [Fact]
    public async Task Children_are_not_checked_for_a_root_category()
    {
        await _command.ExecuteAsync(_id, Model());

        await _transaction.DidNotReceive().QuerySingleOrDefaultAsync<bool>(Arg.Any<string>(), Arg.Any<object?>());
        await _transaction.DidNotReceive().QuerySingleOrDefaultAsync<ParentRow>(Arg.Any<string>(), Arg.Any<object?>());
    }

    [Fact]
    public async Task Update_writes_trimmed_names_and_slugs_then_commits()
    {
        await _command.ExecuteAsync(_id, Model(nameAz: " Parfüm ", nameEn: " Fragrance ", slugAz: "parfum", slugEn: "fragrance"));

        var updated = UpdateParameters();
        Assert.Equal(_id, updated.GetProperty("id").GetGuid());
        Assert.Equal("Parfüm", updated.GetProperty("nameAz").GetString());
        Assert.Equal("Fragrance", updated.GetProperty("nameEn").GetString());
        Assert.Equal("parfum", updated.GetProperty("slugAz").GetString());
        Assert.Equal("fragrance", updated.GetProperty("slugEn").GetString());
        Assert.False(updated.GetProperty("isActive").GetBoolean());
        await _transaction.Received(1).CommitAsync();
    }

    [Fact]
    public async Task Unmoved_category_keeps_its_sort_order()
    {
        var parent = Guid.CreateVersion7();
        CurrentIs(parent);
        ParentIs(null);

        await _command.ExecuteAsync(_id, Model(parent, nameAz: "Yeni"));

        Assert.Equal(JsonValueKind.Null, UpdateParameters().GetProperty("sortOrder").ValueKind);
        await _transaction.DidNotReceive().QuerySingleOrDefaultAsync<int>(Arg.Any<string>(), Arg.Any<object?>());
    }

    [Fact]
    public async Task Moved_category_is_appended_after_the_new_siblings()
    {
        var newParent = Guid.CreateVersion7();
        ParentIs(null);
        _transaction.QuerySingleOrDefaultAsync<int>(Arg.Any<string>(), Arg.Any<object?>()).Returns(6);

        await _command.ExecuteAsync(_id, Model(newParent));

        var updated = UpdateParameters();
        Assert.Equal(6, updated.GetProperty("sortOrder").GetInt32());
        Assert.Equal(newParent, updated.GetProperty("parentId").GetGuid());
        var call = _transaction.ReceivedCalls().Single(c => c.GetMethodInfo().Name == nameof(IBestSecretTransaction.QuerySingleOrDefaultAsync)
            && c.GetMethodInfo().GetGenericArguments()[0] == typeof(int));
        Assert.Equal(newParent, JsonSerializer.SerializeToElement(call.GetArguments()[1]).GetProperty("parentId").GetGuid());
    }

    [Fact]
    public async Task Moving_to_the_root_is_appended_among_the_roots()
    {
        CurrentIs(Guid.CreateVersion7());
        _transaction.QuerySingleOrDefaultAsync<int>(Arg.Any<string>(), Arg.Any<object?>()).Returns(3);

        await _command.ExecuteAsync(_id, Model(null));

        Assert.Equal(3, UpdateParameters().GetProperty("sortOrder").GetInt32());
    }

    [Fact]
    public async Task Rebuild_runs_after_the_commit_when_the_azerbaijani_name_changed()
    {
        await _command.ExecuteAsync(_id, Model(nameAz: "Parfümlər"));

        Received.InOrder(() =>
        {
            _transaction.CommitAsync();
            _ = _transaction.DisposeAsync().AsTask();
            _rebuild.ExecuteAsync(_id);
        });
    }

    [Fact]
    public async Task Rebuild_runs_when_the_english_name_changed()
    {
        await _command.ExecuteAsync(_id, Model(nameEn: "Fragrances"));

        await _rebuild.Received(1).ExecuteAsync(_id);
    }

    [Fact]
    public async Task Rebuild_runs_when_the_parent_changed()
    {
        ParentIs(null);

        await _command.ExecuteAsync(_id, Model(Guid.CreateVersion7()));

        await _rebuild.Received(1).ExecuteAsync(_id);
    }

    [Fact]
    public async Task Rebuild_is_skipped_when_only_slugs_or_active_flag_changed()
    {
        await _command.ExecuteAsync(_id, Model(slugAz: "new-slug", slugEn: "new-slug-en"));

        await _transaction.Received(1).CommitAsync();
        await _rebuild.DidNotReceive().ExecuteAsync(Arg.Any<Guid>());
    }

    [Fact]
    public async Task Rebuild_is_skipped_when_names_differ_only_by_padding()
    {
        await _command.ExecuteAsync(_id, Model(nameAz: "  Ətir ", nameEn: "Perfume  "));

        await _rebuild.DidNotReceive().ExecuteAsync(Arg.Any<Guid>());
    }

    [Fact]
    public async Task Null_model_is_rejected()
    {
        await Assert.ThrowsAsync<ArgumentNullException>(() => _command.ExecuteAsync(_id, null!));
    }
}
