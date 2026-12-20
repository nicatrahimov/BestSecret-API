using BestSecret.Products.Implementation.Validators;

namespace BestSecret.Products.Tests.Validators;

public sealed class ActiveProductRulesTests
{
    private readonly ActiveProductRules _rules = new();

    [Fact]
    public void Complete_product_has_no_violations()
    {
        Assert.Empty(_rules.Check("Ad", "Name", 1, 1));
    }

    [Fact]
    public void Empty_names_categories_and_audiences_are_reported_with_their_keys()
    {
        var violations = _rules.Check("", "", 0, 0);

        Assert.Equal(
            [
                new ProductRuleViolation("nameAz", "An active product needs both names."),
                new ProductRuleViolation("nameEn", "An active product needs both names."),
                new ProductRuleViolation("categoryIds", "An active product needs at least one category."),
                new ProductRuleViolation("audienceIds", "An active product needs at least one audience.")
            ],
            violations);
    }

    [Fact]
    public void Only_the_missing_part_is_reported()
    {
        var violation = Assert.Single(_rules.Check("Ad", "", 2, 3));

        Assert.Equal("nameEn", violation.Key);
    }
}
