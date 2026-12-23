using BestSecret.Api.Features.Import;
using BestSecret.Audiences.Queries;
using BestSecret.Categories.Models;
using BestSecret.Categories.Queries;
using BestSecret.Sql.Queries;
using NSubstitute;

namespace BestSecret.Api.Tests.Import;

public sealed class ImportCatalogQueryTests
{
    [Fact]
    public async Task Empty_database_projects_seeded_audiences_without_calling_the_other_queries()
    {
        var schema = Substitute.For<IBestSecretSingleOrDefaultQuery<bool>>();
        var products = Substitute.For<IBestSecretQuery<ImportedProductReference>>();
        var categories = Substitute.For<IGetAdminCategoryTreeQuery>();
        var audiences = Substitute.For<IGetAudiencesQuery>();
        var query = new ImportCatalogQuery(schema, products, categories, audiences);

        var state = await query.QueryAsync();

        Assert.Equal(new[] { "kids", "men", "women" }, state.Audiences.Keys.Order());
        Assert.Empty(state.Products);
        Assert.Empty(state.Categories);
        Assert.Empty(categories.ReceivedCalls());
        Assert.Empty(audiences.ReceivedCalls());
        Assert.Empty(products.ReceivedCalls());
    }

    [Fact]
    public async Task Indexes_both_category_slugs_and_existing_external_references()
    {
        var schema = Substitute.For<IBestSecretSingleOrDefaultQuery<bool>>();
        schema.QueryAsync(Arg.Any<string>()).Returns(true);
        var products = Substitute.For<IBestSecretQuery<ImportedProductReference>>();
        var product = new ImportedProductReference(Guid.CreateVersion7(), "ref-1", null);
        products.QueryAsync(Arg.Any<string>()).Returns([product]);
        var categories = Substitute.For<IGetAdminCategoryTreeQuery>();
        var category = new AdminCategoryNodeModel(Guid.CreateVersion7(), null, "Ətir", "Perfume", "etir", "perfume", null, true, 0, 0, []);
        categories.QueryAsync().Returns([category]);
        var audiences = Substitute.For<IGetAudiencesQuery>();
        audiences.QueryAsync().Returns([]);
        var query = new ImportCatalogQuery(schema, products, categories, audiences);

        var state = await query.QueryAsync();

        Assert.Same(state.Categories["etir"], state.Categories["perfume"]);
        Assert.Equal(product, state.Products["ref-1"]);
    }
}
