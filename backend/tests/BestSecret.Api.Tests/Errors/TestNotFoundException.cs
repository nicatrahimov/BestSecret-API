using BestSecret.Common.Exceptions;

namespace BestSecret.Api.Tests.Errors;

internal sealed class TestNotFoundException() : NotFoundException("Thing 1 was not found.");
