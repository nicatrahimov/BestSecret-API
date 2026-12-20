using System.ComponentModel.DataAnnotations;
using BestSecret.Api.Features.Admin.Shared.Requests;
using Microsoft.AspNetCore.Http;

namespace BestSecret.Api.Tests.Admin;

public sealed class UploadImageRequestTests
{
    private const long TenMb = 10_485_760;

    private IFormFile File(long length) => new FormFile(new MemoryStream([1, 2, 3]), 0, length, "file", "a.jpg");

    private List<ValidationResult> Validate(UploadImageRequest request)
    {
        var results = new List<ValidationResult>();
        Validator.TryValidateObject(request, new ValidationContext(request), results, validateAllProperties: true);

        return results;
    }

    private void AssertFileError(UploadImageRequest request, string message)
    {
        var error = Assert.Single(Validate(request));

        Assert.Equal(message, error.ErrorMessage);
        Assert.Equal(["file"], error.MemberNames);
    }

    [Fact]
    public void No_file_gives_the_count_error() =>
        AssertFileError(new UploadImageRequest(), "Upload exactly 1 file.");

    [Fact]
    public void An_empty_file_gives_the_size_error() =>
        AssertFileError(new UploadImageRequest { File = File(0) }, "The file must be at most 10 MB.");

    [Fact]
    public void A_file_over_10_mb_gives_the_size_error() =>
        AssertFileError(new UploadImageRequest { File = File(TenMb + 1) }, "The file must be at most 10 MB.");

    [Fact]
    public void A_file_of_1_byte_to_10_mb_is_valid()
    {
        Assert.Empty(Validate(new UploadImageRequest { File = File(1) }));
        Assert.Empty(Validate(new UploadImageRequest { File = File(TenMb) }));
    }

    [Fact]
    public async Task Open_stream_reads_the_file()
    {
        var request = new UploadImageRequest { File = File(3) };

        await using var stream = request.OpenStream();

        Assert.Equal(3, stream.Length);
    }
}
