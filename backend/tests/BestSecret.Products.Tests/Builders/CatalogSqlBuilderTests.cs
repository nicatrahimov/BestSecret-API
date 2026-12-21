using BestSecret.Common.Implementation.Text;
using BestSecret.Products.Implementation.Builders;
using BestSecret.Products.Models;

namespace BestSecret.Products.Tests.Builders;

public sealed class CatalogSqlBuilderTests
{
    private const string RecommendedOrder =
        "s.in_stock DESC, p.is_featured DESC, p.is_best_seller DESC, p.is_new DESC, p.sort_order, lower(p.brand), p.name_az";

    private readonly CatalogSqlBuilder _builder = new(new SearchTextBuilder(), new LikePatternEscaper());

    private CatalogFilterModel Filter(
        string? audience = null, string? category = null, string? query = null,
        bool onSale = false, bool featured = false, bool bestSeller = false, bool isNew = false,
        CatalogSort sort = CatalogSort.Recommended, string lang = "az") =>
        new(audience, category, query, onSale, featured, bestSeller, isNew, sort, lang, 1, 24);

    [Fact]
    public void Empty_filter_has_no_conditions_and_no_parameters()
    {
        var (where, parameters) = _builder.BuildWhere(Filter());

        Assert.Equal(string.Empty, where);
        Assert.Empty(parameters);
    }

    [Fact]
    public void Audience_is_trimmed_lower_cased_and_filtered_by_code_or_slug()
    {
        var (where, parameters) = _builder.BuildWhere(Filter(audience: "  WoMen "));

        Assert.Equal("women", parameters["audience"]);
        Assert.Contains("a.code = @audience OR a.slug_az = @audience OR a.slug_en = @audience", where);
        Assert.Contains("FROM product_audiences pa", where);
        Assert.Single(parameters);
    }

    [Fact]
    public void Category_is_trimmed_lower_cased_and_matches_active_category_or_its_parent()
    {
        var (where, parameters) = _builder.BuildWhere(Filter(category: " ETIR "));

        Assert.Equal("etir", parameters["category"]);
        Assert.Contains("r.slug_az = @category OR r.slug_en = @category", where);
        Assert.Contains("r.id = c.id OR r.id = c.parent_id", where);
        Assert.Single(parameters);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData(null)]
    public void Blank_audience_and_category_add_nothing(string? blank)
    {
        var (where, parameters) = _builder.BuildWhere(Filter(audience: blank, category: blank));

        Assert.Equal(string.Empty, where);
        Assert.Empty(parameters);
    }

    [Fact]
    public void Query_words_become_numbered_like_parameters_in_order()
    {
        var (where, parameters) = _builder.BuildWhere(Filter(query: "Chanel  Bleu"));

        Assert.Equal(" AND p.search_text LIKE '%' || @t0 || '%' AND p.search_text LIKE '%' || @t1 || '%'", where);
        Assert.Equal(["t0", "t1"], parameters.Keys);
        Assert.Equal("chanel", parameters["t0"]);
        Assert.Equal("bleu", parameters["t1"]);
    }

    [Fact]
    public void Query_words_are_normalized_like_the_stored_search_text()
    {
        var (_, parameters) = _builder.BuildWhere(Filter(query: "Ətir ŞƏRQ"));

        Assert.Equal("etir", parameters["t0"]);
        Assert.Equal("serq", parameters["t1"]);
    }

    [Fact]
    public void Like_wildcards_and_backslashes_in_words_are_escaped()
    {
        var (_, parameters) = _builder.BuildWhere(Filter(query: @"50%_off a\b"));

        Assert.Equal(@"50\%\_off", parameters["t0"]);
        Assert.Equal(@"a\\b", parameters["t1"]);
    }

    [Fact]
    public void Word_text_never_appears_in_the_sql()
    {
        var (where, _) = _builder.BuildWhere(Filter(query: "'; drop table products; --"));

        Assert.DoesNotContain("drop", where);
        Assert.DoesNotContain("'; ", where);
    }

    [Fact]
    public void Only_the_first_ten_words_are_used()
    {
        var (where, parameters) = _builder.BuildWhere(Filter(query: "a1 b2 c3 d4 e5 f6 g7 h8 i9 j10 k11 l12"));

        Assert.Equal(["t0", "t1", "t2", "t3", "t4", "t5", "t6", "t7", "t8", "t9"], parameters.Keys);
        Assert.Equal("j10", parameters["t9"]);
        Assert.Contains("@t9", where);
        Assert.DoesNotContain("@t10", where);
    }

    [Fact]
    public void Each_flag_adds_its_own_condition()
    {
        Assert.Equal(" AND s.max_discount > 0", _builder.BuildWhere(Filter(onSale: true)).Where);
        Assert.Equal(" AND p.is_featured", _builder.BuildWhere(Filter(featured: true)).Where);
        Assert.Equal(" AND p.is_best_seller", _builder.BuildWhere(Filter(bestSeller: true)).Where);
        Assert.Equal(" AND p.is_new", _builder.BuildWhere(Filter(isNew: true)).Where);
    }

    [Fact]
    public void Conditions_are_appended_in_a_fixed_order_and_flags_add_no_parameters()
    {
        var (where, parameters) = _builder.BuildWhere(
            Filter(audience: "men", category: "etir", query: "bleu", onSale: true, featured: true, bestSeller: true, isNew: true));

        var order = new[] { "@audience", "@category", "@t0", "s.max_discount", "p.is_featured", "p.is_best_seller", "p.is_new" }
            .Select(marker => where.IndexOf(marker, StringComparison.Ordinal)).ToList();
        Assert.DoesNotContain(-1, order);
        Assert.Equal(order.Order(), order);
        Assert.Equal(["audience", "category", "t0"], parameters.Keys);
    }

    [Theory]
    [InlineData("az", "p.name_az")]
    [InlineData("en", "p.name_en")]
    [InlineData("ru", "p.name_az")]
    public void Name_sorts_use_the_column_of_the_language(string lang, string column)
    {
        Assert.Equal($"d.effective_price ASC NULLS LAST, {column}", _builder.OrderBy(Filter(sort: CatalogSort.PriceAsc, lang: lang)));
        Assert.Equal($"d.effective_price DESC NULLS LAST, {column}", _builder.OrderBy(Filter(sort: CatalogSort.PriceDesc, lang: lang)));
        Assert.Equal($"lower(p.brand), {column}", _builder.OrderBy(Filter(sort: CatalogSort.Name, lang: lang)));
    }

    [Fact]
    public void Discount_sort_puts_biggest_discount_first_then_recommended_order()
    {
        Assert.Equal($"s.max_discount DESC, {RecommendedOrder}", _builder.OrderBy(Filter(sort: CatalogSort.Discount)));
    }

    [Theory]
    [InlineData("az")]
    [InlineData("en")]
    public void Recommended_sort_is_the_same_for_every_language(string lang)
    {
        Assert.Equal(RecommendedOrder, _builder.OrderBy(Filter(sort: CatalogSort.Recommended, lang: lang)));
    }

    [Fact]
    public void Unknown_sort_falls_back_to_recommended_order()
    {
        Assert.Equal(RecommendedOrder, _builder.OrderBy(Filter(sort: (CatalogSort)999)));
    }
}
