using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using AuthApi.DTOs;
using AuthApi.Models;
using AuthApi.Interfaces.Repositories;
using AuthApi.Interfaces.Services;
using Microsoft.AspNetCore.Identity;
using Microsoft.IdentityModel.Tokens;

namespace AuthApi.Services;

public class AuthService : IAuthService
{
    private readonly IUserRepository _repository;
    private readonly IConfiguration _configuration;
    private readonly IPasswordHasher<User> _passwordHasher;

    public AuthService(
        IUserRepository repository,
        IConfiguration configuration,
        IPasswordHasher<User> passwordHasher)
    {
        _repository = repository;
        _configuration = configuration;
        _passwordHasher = passwordHasher;
    }

    // Register
    public async Task<bool> RegisterAsync(RegisterDto dto)
    {
        var email = dto.Email.Trim().ToLowerInvariant();

        var existingUser =
            await _repository.GetByEmailAsync(email);

        if (existingUser is not null)
            return false;

        var user = new User
        {
            FullName = dto.FullName.Trim(),
            Email = email,
            Role = "User"
        };

        user.PasswordHash = _passwordHasher.HashPassword(
            user,
            dto.Password
        );

        return await _repository.AddAsync(user);
    }

    // Login
    public async Task<AuthResponseDto?> LoginAsync(
        LoginDto dto)
    {
        var email = dto.Email.Trim().ToLowerInvariant();

        var user =
            await _repository.GetByEmailAsync(email);

        if (user is null)
            return null;

        var result = _passwordHasher.VerifyHashedPassword(
            user,
            user.PasswordHash,
            dto.Password
        );

        if (result == PasswordVerificationResult.Failed)
            return null;

        if (result ==
            PasswordVerificationResult.SuccessRehashNeeded)
        {
            user.PasswordHash = _passwordHasher.HashPassword(
                user,
                dto.Password
            );

            await _repository.SaveChangesAsync();
        }

        return GenerateToken(user);
    }

    // Profile
    public async Task<UserDto?> GetProfileAsync(int userId)
    {
        var user = await _repository.GetByIdAsync(userId);

        if (user is null)
            return null;

        return MapToDto(user);
    }

    // Generate JWT
    private AuthResponseDto GenerateToken(User user)
    {
        var jwt = _configuration.GetSection("Jwt");

        var secret = jwt["Key"]
            ?? throw new InvalidOperationException(
                "JWT key is missing."
            );

        var claims = new List<Claim>
        {
            new Claim(
                ClaimTypes.NameIdentifier,
                user.Id.ToString()
            ),

            new Claim(
                ClaimTypes.Name,
                user.FullName
            ),

            new Claim(
                ClaimTypes.Email,
                user.Email
            ),

            new Claim(
                ClaimTypes.Role,
                user.Role
            ),

            new Claim(
                JwtRegisteredClaimNames.Jti,
                Guid.NewGuid().ToString()
            )
        };

        var key = new SymmetricSecurityKey(
            Encoding.UTF8.GetBytes(secret)
        );

        var credentials = new SigningCredentials(
            key,
            SecurityAlgorithms.HmacSha256
        );

        var expiresAt = DateTime.UtcNow.AddMinutes(
            jwt.GetValue<int>("ExpiresInMinutes")
        );

        var token = new JwtSecurityToken(
            issuer: jwt["Issuer"],
            audience: jwt["Audience"],
            claims: claims,
            expires: expiresAt,
            signingCredentials: credentials
        );

        return new AuthResponseDto
        {
            Token = new JwtSecurityTokenHandler()
                .WriteToken(token),

            ExpiresAt = expiresAt,

            User = MapToDto(user)
        };
    }

    // Mapping
    private static UserDto MapToDto(User user)
    {
        return new UserDto
        {
            Id = user.Id,
            FullName = user.FullName,
            Email = user.Email,
            Role = user.Role
        };
    }
}