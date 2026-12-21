using BestSecret.Storage;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Infrastructure;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace BestSecret.Api.Features.Admin.Shared.Filters;

/// <summary>
/// Turns an <see cref="InvalidImageException"/> into the usual 400 validation problem, reported under the request's
/// own field name instead of the storage contract's <c>files</c>.
/// </summary>
public sealed class ImageErrorKeyFilter(ProblemDetailsFactory problemDetailsFactory, string key) : IExceptionFilter
{
    public void OnException(ExceptionContext context)
    {
        ArgumentNullException.ThrowIfNull(context);

        if (context.Exception is not InvalidImageException exception)
        {
            return;
        }

        var modelState = new ModelStateDictionary();
        foreach (var message in exception.Errors.SelectMany(e => e.Value))
        {
            modelState.AddModelError(key, message);
        }

        var problem = problemDetailsFactory.CreateValidationProblemDetails(
            context.HttpContext, modelState, StatusCodes.Status400BadRequest);
        context.Result = new BadRequestObjectResult(problem) { ContentTypes = { "application/problem+json" } };
        context.ExceptionHandled = true;
    }
}
