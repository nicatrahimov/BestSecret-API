namespace BestSecret.Products.Models;

public interface ISaveProductValidator
{
    Dictionary<string, string[]> Validate(SaveProductModel model);
}
