using System.ComponentModel.DataAnnotations;

namespace BestSecret.Api.Features.Admin.Users.Requests;

public sealed record SetAdminPasswordRequest([Required] string Password);
