using System.Collections.Immutable;

namespace BestSecret.Api.Features.Import;

internal sealed record ImportReport(bool DryRun, ImmutableList<ImportItemResult> Items)
{
    public int Created => Items.Count(item => item.Kind == "product" && item.Status == "created");
    public int Updated => Items.Count(item => item.Kind == "product" && item.Status == "updated");
    public int Inactive => Items.Count(item => item.Status != "error" && item.Inactive);
    public int Errors => Items.Count(item => item.Status == "error");
}
