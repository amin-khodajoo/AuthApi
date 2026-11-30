using AuthApi.DTOs;

namespace AuthApi.Interfaces.Services;

public interface IAuthService
{
    Task<bool> RegisterAsync(RegisterDto dto);

    Task<AuthResponseDto?> LoginAsync(LoginDto dto);

    Task<UserDto?> GetProfileAsync(int userId);
}