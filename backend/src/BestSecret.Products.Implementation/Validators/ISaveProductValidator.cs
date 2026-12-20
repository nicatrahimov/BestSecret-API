using BestSecret.Products.Models;

namespace BestSecret.Products.Implementation.Validators;

internal interface ISaveProductValidator
{
    Dictionary<string, string[]> Validate(SaveProductModel model);
}
