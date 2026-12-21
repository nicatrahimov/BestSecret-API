using BestSecret.Common.Exceptions;

namespace BestSecret.Admins.Exceptions;

public sealed class AdminConflictException(string message)
    : ConflictException(message, new Dictionary<string, object?>());
