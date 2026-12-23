using System.Text.Json;
using BestSecret.Api.Features.Import;

namespace BestSecret.Api.Tests.Import;

public sealed class ImportFileTests
{
    [Fact]
    public async Task A_bad_row_does_not_discard_valid_items_and_the_report_contains_counts()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        var directory = Directory.CreateTempSubdirectory("bestsecret-import-");
        try
        {
            var source = Path.Combine(directory.FullName, "catalog.json");
            await File.WriteAllTextAsync(source, """
                {"categories":[null,{"key":"perfume","nameAz":"Ətir","nameEn":"Perfume"}],
                 "products":[{"externalRef":"bad","variants":[{"price":{}}]},{"externalRef":"valid","brand":"Test"}]}
                """, cancellationToken);
            var file = new ImportFile();
            var data = await file.ReadAsync(source, cancellationToken);

            Assert.Equal("perfume", Assert.Single(data.Catalog.Categories).Key);
            Assert.Equal("valid", Assert.Single(data.Catalog.Products).ExternalRef);
            Assert.Equal(2, data.Errors.Count);

            var path = await file.WriteReportAsync(source, new ImportReport(false, data.Errors), cancellationToken);
            Assert.Equal(source + ".report.json", path);
            using var report = JsonDocument.Parse(await File.ReadAllTextAsync(path, cancellationToken));
            Assert.Equal(2, report.RootElement.GetProperty("errors").GetInt32());
        }
        finally
        {
            directory.Delete(recursive: true);
        }
    }
}
