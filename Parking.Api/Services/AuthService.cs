using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Microsoft.AspNetCore.Identity;
using Microsoft.IdentityModel.Tokens;
using Parking.Api.Dtos;
using Parking.Api.Entities;
using Parking.Api.Repositories;

namespace Parking.Api.Services;

public class AuthService : IAuthService
{
    private readonly IUserRepository userRepository;
    private readonly IConfiguration config;
    private readonly PasswordHasher<AppUser> hasher = new();

    public AuthService(IUserRepository userRepository, IConfiguration config)
    {
        this.userRepository = userRepository;
        this.config = config;
    }

    public async Task<AuthResponse?> RegisterAsync(RegisterRequest request)
    {
        var email = request.Email.Trim().ToLower();

        if (await userRepository.GetByEmailAsync(email) != null)
        {
            return null;
        }

        var user = new AppUser
        {
            Id = Guid.NewGuid(),
            Email = email,
            FullName = request.FullName.Trim()
        };
        user.PasswordHash = hasher.HashPassword(user, request.Password);

        await userRepository.AddAsync(user);
        return CreateResponse(user);
    }

    public async Task<AuthResponse?> LoginAsync(LoginRequest request)
    {
        var user = await userRepository.GetByEmailAsync(request.Email.Trim().ToLower());
        if (user == null)
        {
            return null;
        }

        var result = hasher.VerifyHashedPassword(user, user.PasswordHash, request.Password);
        if (result == PasswordVerificationResult.Failed)
        {
            return null;
        }

        return CreateResponse(user);
    }

    private AuthResponse CreateResponse(AppUser user)
    {
        return new AuthResponse
        {
            Token = CreateToken(user),
            Email = user.Email,
            FullName = user.FullName
        };
    }

    // The token holds the user id, so other endpoints know who is calling.
    private string CreateToken(AppUser user)
    {
        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(config["Jwt:Key"]!));

        var token = new JwtSecurityToken(
            issuer: config["Jwt:Issuer"],
            audience: config["Jwt:Audience"],
            claims: [new Claim(ClaimTypes.NameIdentifier, user.Id.ToString())],
            expires: DateTime.UtcNow.AddMinutes(int.Parse(config["Jwt:ExpiresMinutes"]!)),
            signingCredentials: new SigningCredentials(key, SecurityAlgorithms.HmacSha256));

        return new JwtSecurityTokenHandler().WriteToken(token);
    }
}
