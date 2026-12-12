namespace FreelancerManager.Application.DTOs;

public sealed record RegisterRequestDto(string Name, string Email, string Password);
public sealed record LoginRequestDto(string Email, string Password);

public sealed record AuthResponseDto(
    string Token,
    DateTime ExpiresAt,
    Guid UserId,
    string Name,
    string Email);

public sealed record CurrentUserDto(Guid Id, string Name, string Email, DateTime CreatedAt);
