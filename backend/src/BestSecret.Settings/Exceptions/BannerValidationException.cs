using BestSecret.Common.Exceptions;

namespace BestSecret.Settings.Exceptions;

public sealed class BannerValidationException(IReadOnlyDictionary<string, string[]> errors)
    : ValidationFailedException(errors, "Banner validation failed.");
