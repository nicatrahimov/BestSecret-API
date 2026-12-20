using System.ComponentModel.DataAnnotations;

namespace BestSecret.Api.Features.Admin.Auth.Requests;

public sealed record LoginRequest(
    [Required, MaxLength(50)] string Username,
    [Required, MaxLength(128)] string Password);
