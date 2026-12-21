using System.ComponentModel.DataAnnotations;

namespace BestSecret.Api.Features.Admin.Auth.Requests;

public sealed record ChangeOwnPasswordRequest([Required] string CurrentPassword, [Required] string NewPassword);
