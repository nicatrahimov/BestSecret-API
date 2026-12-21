using BestSecret.Api.Features.Admin.Shared.Filters;
using BestSecret.Storage;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Abstractions;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.Mvc.Infrastructure;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.Routing;
using NSubstitute;

namespace BestSecret.Api.Tests.Admin;

public sealed class ImageErrorKeyFilterTests
{
    private readonly ProblemDetailsFactory _factory = Substitute.For<ProblemDetailsFactory>();
    private readonly ImageErrorKeyFilter _filter;

    public ImageErrorKeyFilterTests()
    {
        _factory.CreateValidationProblemDetails(Arg.Any<HttpContext>(), Arg.Any<ModelStateDictionary>(), Arg.Any<int?>())
            .Returns(call => new ValidationProblemDetails(call.Arg<ModelStateDictionary>())
            {
                Status = 400,
                Title = "One or more validation errors occurred.",
            });
        _filter = new ImageErrorKeyFilter(_factory, "file");
    }

    private ExceptionContext ContextFor(Exception exception) =>
        new(new ActionContext(new DefaultHttpContext(), new RouteData(), new ActionDescriptor()), [])
        {
            Exception = exception,
        };

    [Fact]
    public void Invalid_image_becomes_a_400_validation_problem_under_the_given_key()
    {
        var context = ContextFor(new InvalidImageException("Not a supported image."));

        _filter.OnException(context);

        var result = Assert.IsType<BadRequestObjectResult>(context.Result);
        Assert.Equal(400, result.StatusCode);
        Assert.Equal(["application/problem+json"], result.ContentTypes);
        var problem = Assert.IsType<ValidationProblemDetails>(result.Value);
        Assert.Equal(["file"], problem.Errors.Keys);
        Assert.Equal(["Not a supported image."], problem.Errors["file"]);
        Assert.True(context.ExceptionHandled);
    }

    [Fact]
    public void Other_exceptions_are_left_alone()
    {
        var context = ContextFor(new InvalidOperationException("boom"));

        _filter.OnException(context);

        Assert.Null(context.Result);
        Assert.False(context.ExceptionHandled);
    }
}
