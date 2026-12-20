using System.ComponentModel.DataAnnotations;
using BestSecret.Api.Features.Admin.Products.Requests;
using Microsoft.AspNetCore.Http;

namespace BestSecret.Api.Tests.Products;

public sealed class UploadImagesRequestTests
{
    private const long TenMb = 10_485_760;

    private IFormFile File(long length) => new FormFile(new MemoryStream(), 0, length, "files", "a.jpg");

    private List<ValidationResult> Validate(UploadImagesRequest request)
    {
        var results = new List<ValidationResult>();
        Validator.TryValidateObject(request, new ValidationContext(request), results, validateAllProperties: true);

        return results;
    }

    private void AssertFilesError(UploadImagesRequest request, string message)
    {
        var error = Assert.Single(Validate(request));

        Assert.Equal(message, error.ErrorMessage);
        Assert.Equal(["files"], error.MemberNames);
    }

    [Fact]
    public void No_files_property_gives_the_count_error() =>
        AssertFilesError(new UploadImagesRequest(), "Upload 1–10 files.");

    [Fact]
    public void Zero_files_give_the_count_error() =>
        AssertFilesError(new UploadImagesRequest { Files = [] }, "Upload 1–10 files.");

    [Fact]
    public void Eleven_files_give_the_count_error() =>
        AssertFilesError(new UploadImagesRequest { Files = [.. Enumerable.Range(0, 11).Select(_ => File(100))] }, "Upload 1–10 files.");

    [Fact]
    public void An_empty_file_gives_the_size_error() =>
        AssertFilesError(new UploadImagesRequest { Files = [File(100), File(0)] }, "Each file must be at most 10 MB.");

    [Fact]
    public void A_file_over_10_mb_gives_the_size_error() =>
        AssertFilesError(new UploadImagesRequest { Files = [File(TenMb + 1)] }, "Each file must be at most 10 MB.");

    [Fact]
    public void One_to_ten_files_within_limits_are_valid()
    {
        Assert.Empty(Validate(new UploadImagesRequest { Files = [File(1)] }));
        Assert.Empty(Validate(new UploadImagesRequest { Files = [.. Enumerable.Range(0, 10).Select(_ => File(TenMb))] }));
    }

    [Fact]
    public void Open_streams_returns_one_stream_per_file()
    {
        var request = new UploadImagesRequest { Files = [File(1), File(1)] };

        var streams = request.OpenStreams();

        Assert.Equal(2, streams.Count);
    }
}
