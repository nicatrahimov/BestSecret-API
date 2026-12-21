using Microsoft.AspNetCore.Mvc;

namespace BestSecret.Api.Features.Admin.Shared.Filters;

/// <summary>Reports invalid-image errors of a single-file upload action under <c>key</c> (e.g. <c>file</c>).</summary>
[AttributeUsage(AttributeTargets.Method)]
public sealed class ImageErrorKeyAttribute : TypeFilterAttribute
{
    public ImageErrorKeyAttribute(string key)
        : base(typeof(ImageErrorKeyFilter))
    {
        Arguments = [key];
    }
}
