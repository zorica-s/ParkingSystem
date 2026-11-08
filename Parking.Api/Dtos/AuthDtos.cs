using System.ComponentModel.DataAnnotations;

namespace Parking.Api.Dtos;

public class RegisterRequest
{
    [Required] public string Email { get; set; } = "";
    [Required] public string Password { get; set; } = "";
    [Required] public string FullName { get; set; } = "";
}

public class LoginRequest
{
    [Required] public string Email { get; set; } = "";
    [Required] public string Password { get; set; } = "";
}

public class AuthResponse
{
    public string Token { get; set; } = "";
    public string Email { get; set; } = "";
    public string FullName { get; set; } = "";
}
