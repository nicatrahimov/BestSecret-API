using System.Collections.Immutable;

namespace BestSecret.Products.Implementation.Validators;

/// <summary>The checks that apply only to active products. One implementation, shared by save and flags.</summary>
internal interface IActiveProductRules
{
    /// <summary>Names are the trimmed names; the counts are the numbers of linked categories and audiences.</summary>
    ImmutableList<ProductRuleViolation> Check(string nameAz, string nameEn, int categoryCount, int audienceCount);
}
