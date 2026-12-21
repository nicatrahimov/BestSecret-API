using System.ComponentModel.DataAnnotations;

namespace BestSecret.Api.Features.Admin.Users.Requests;

public sealed record CreateAdminUserRequest([Required] string Username, [Required] string Password);
