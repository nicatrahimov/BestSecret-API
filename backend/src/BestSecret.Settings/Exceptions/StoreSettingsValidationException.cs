using BestSecret.Common.Exceptions;

namespace BestSecret.Settings.Exceptions;

public sealed class StoreSettingsValidationException(IReadOnlyDictionary<string, string[]> errors)
    : ValidationFailedException(errors, "Store settings validation failed.");
