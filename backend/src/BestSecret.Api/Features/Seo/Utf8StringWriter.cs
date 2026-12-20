using System.Globalization;
using System.Text;

namespace BestSecret.Api.Features.Seo;

internal sealed class Utf8StringWriter(StringBuilder builder) : StringWriter(builder, CultureInfo.InvariantCulture)
{
    public override Encoding Encoding => Encoding.UTF8;
}
