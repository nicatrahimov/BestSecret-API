using BestSecret.Common.Implementation.Text;
using BestSecret.Products.Implementation.Builders;
using BestSecret.Products.Models;

namespace BestSecret.Products.Tests.Builders;

public sealed class AdminProductSqlBuilderTests
{
    private readonly AdminProductSqlBuilder _builder = new(new SearchTextBuilder(), new LikePatternEscaper());

    private AdminProductFilterModel Filter(
        string? query = null, AdminProductStatus status = AdminProductStatus.All,
        Guid? categoryId = null, string? audienceCode = null) =>
        new(query, status, categoryId, audienceCode, 1, 25);

    [Fact]
    public void Empty_filter_has_no_conditions_and_no_parameters()
    {
        var (where, parameters) = _builder.BuildWhere(Filter());

        Assert.Equal(string.Empty, where);
        Assert.Empty(parameters);
    }

    [Fact]
    public void Active_status_filters_on_is_active()
    {
        Assert.Equal(" AND p.is_active", _builder.BuildWhere(Filter(status: AdminProductStatus.Active)).Where);
    }

    [Fact]
    public void Inactive_status_filters_on_not_is_active()
    {
        Assert.Equal(" AND NOT p.is_active", _builder.BuildWhere(Filter(status: AdminProductStatus.Inactive)).Where);
    }

    [Fact]
    public void Needs_attention_status_is_exactly_the_needs_attention_expression()
    {
        var (where, parameters) = _builder.BuildWhere(Filter(status: AdminProductStatus.NeedsAttention));

        Assert.Equal($" AND {_builder.NeedsAttentionExpression}", where);
        Assert.Empty(parameters);
    }

    [Fact]
    public void Needs_attention_expression_is_inactive_and_missing_names_categories_or_audiences()
    {
        var expression = _builder.NeedsAttentionExpression;

        Assert.StartsWith("NOT p.is_active AND (", expression);
        Assert.Contains("p.name_az = ''", expression);
        Assert.Contains("p.name_en = ''", expression);
        Assert.Contains("NOT EXISTS (SELECT 1 FROM product_categories pc WHERE pc.product_id = p.id)", expression);
        Assert.Contains("NOT EXISTS (SELECT 1 FROM product_audiences pa WHERE pa.product_id = p.id)", expression);
    }

    [Fact]
    public void Category_matches_the_category_itself_or_its_children()
    {
        var id = Guid.NewGuid();

        var (where, parameters) = _builder.BuildWhere(Filter(categoryId: id));

        Assert.Contains("FROM product_categories pc JOIN categories c ON c.id = pc.category_id", where);
        Assert.Contains("c.id = @categoryId OR c.parent_id = @categoryId", where);
        Assert.Equal(id, parameters["categoryId"]);
        Assert.Single(parameters);
    }

    [Fact]
    public void Audience_is_trimmed_lower_cased_and_matched_by_code()
    {
        var (where, parameters) = _builder.BuildWhere(Filter(audienceCode: "  WoMen "));

        Assert.Contains("a.code = @audience", where);
        Assert.Contains("FROM product_audiences pa JOIN audiences a ON a.id = pa.audience_id", where);
        Assert.Equal("women", parameters["audience"]);
        Assert.Single(parameters);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData(null)]
    public void Blank_audience_and_query_add_nothing(string? blank)
    {
        var (where, parameters) = _builder.BuildWhere(Filter(query: blank, audienceCode: blank));

        Assert.Equal(string.Empty, where);
        Assert.Empty(parameters);
    }

    [Fact]
    public void Query_words_become_numbered_escaped_like_parameters_in_order()
    {
        var (where, parameters) = _builder.BuildWhere(Filter(query: @"Chanel 50%_off"));

        Assert.Equal(" AND p.search_text LIKE '%' || @t0 || '%' AND p.search_text LIKE '%' || @t1 || '%'", where);
        Assert.Equal(["t0", "t1"], parameters.Keys);
        Assert.Equal("chanel", parameters["t0"]);
        Assert.Equal(@"50\%\_off", parameters["t1"]);
    }

    [Fact]
    public void Word_text_never_appears_in_the_sql()
    {
        var (where, _) = _builder.BuildWhere(Filter(query: "'; drop table products; --"));

        Assert.DoesNotContain("drop", where);
    }

    [Fact]
    public void Only_the_first_ten_words_are_used()
    {
        var (where, parameters) = _builder.BuildWhere(Filter(query: "a1 b2 c3 d4 e5 f6 g7 h8 i9 j10 k11 l12"));

        Assert.Equal(10, parameters.Count);
        Assert.Equal("j10", parameters["t9"]);
        Assert.Contains("@t9", where);
        Assert.DoesNotContain("@t10", where);
    }

    [Fact]
    public void Conditions_are_appended_in_a_fixed_order()
    {
        var (where, parameters) = _builder.BuildWhere(
            Filter(query: "bleu", status: AdminProductStatus.Active, categoryId: Guid.NewGuid(), audienceCode: "men"));

        var order = new[] { "p.is_active", "@categoryId", "@audience", "@t0" }
            .Select(marker => where.IndexOf(marker, StringComparison.Ordinal)).ToList();
        Assert.DoesNotContain(-1, order);
        Assert.Equal(order.Order(), order);
        Assert.Equal(["categoryId", "audience", "t0"], parameters.Keys);
    }
}
