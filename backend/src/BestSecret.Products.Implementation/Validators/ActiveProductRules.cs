using System.Collections.Immutable;

namespace BestSecret.Products.Implementation.Validators;

internal sealed class ActiveProductRules : IActiveProductRules
{
    public ImmutableList<ProductRuleViolation> Check(string nameAz, string nameEn, int categoryCount, int audienceCount)
    {
        var violations = ImmutableList.CreateBuilder<ProductRuleViolation>();

        if (nameAz.Length == 0)
        {
            violations.Add(new ProductRuleViolation("nameAz", "An active product needs both names."));
        }

        if (nameEn.Length == 0)
        {
            violations.Add(new ProductRuleViolation("nameEn", "An active product needs both names."));
        }

        if (categoryCount == 0)
        {
            violations.Add(new ProductRuleViolation("categoryIds", "An active product needs at least one category."));
        }

        if (audienceCount == 0)
        {
            violations.Add(new ProductRuleViolation("audienceIds", "An active product needs at least one audience."));
        }

        return violations.ToImmutable();
    }
}
