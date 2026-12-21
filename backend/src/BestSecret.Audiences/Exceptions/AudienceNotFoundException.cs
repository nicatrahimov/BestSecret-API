using BestSecret.Common.Exceptions;

namespace BestSecret.Audiences.Exceptions;

public sealed class AudienceNotFoundException(Guid audienceId)
    : NotFoundException($"Audience {audienceId} was not found.")
{
    public Guid AudienceId { get; } = audienceId;
}
