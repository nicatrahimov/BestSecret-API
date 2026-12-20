using BestSecret.Common.Exceptions;

namespace BestSecret.Admins.Exceptions;

public sealed class AdminNotFoundException(Guid id) : NotFoundException($"Admin user {id} was not found.");
