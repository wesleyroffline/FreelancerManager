using FreelancerManager.Application.DTOs;
using FreelancerManager.Application.Interfaces.Repositories;
using FreelancerManager.Application.Interfaces.Security;
using FreelancerManager.Domain.Entities;
using FreelancerManager.Domain.Exceptions;

namespace FreelancerManager.Application.Services;

public sealed class AuthService(
    IUserRepository userRepository,
    IPasswordHasher passwordHasher,
    ITokenService tokenService) : IAuthService
{
    public const int MinimumPasswordLength = 8;

    // Hash válido no formato do hasher, mas sem senha conhecida.
    // Usado no login com e-mail inexistente para gastar o mesmo tempo
    // de verificação e não vazar, por timing, se a conta existe.
    private const string DummyPasswordHash =
        "pbkdf2-sha256$600000$AAAAAAAAAAAAAAAAAAAAAA==$AAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAA=";

    public async Task<AuthResponseDto> RegisterAsync(RegisterRequestDto request, CancellationToken cancellationToken = default)
    {
        ValidatePassword(request.Password);

        var normalizedEmail = User.NormalizeEmail(request.Email);
        var existing = await userRepository.GetByEmailAsync(normalizedEmail, cancellationToken);
        if (existing is not null)
            throw new ConflictException("Já existe uma conta com este e-mail.");

        var user = new User(request.Name, request.Email, passwordHasher.Hash(request.Password));
        await userRepository.AddAsync(user, cancellationToken);

        return BuildResponse(user);
    }

    public async Task<AuthResponseDto> LoginAsync(LoginRequestDto request, CancellationToken cancellationToken = default)
    {
        var normalizedEmail = User.NormalizeEmail(request.Email);
        var user = await userRepository.GetByEmailAsync(normalizedEmail, cancellationToken);

        // Mesma mensagem e mesmo custo de verificação nos dois casos:
        // e-mail inexistente e senha errada são indistinguíveis.
        var passwordMatches = passwordHasher.Verify(
            request.Password ?? string.Empty,
            user?.PasswordHash ?? DummyPasswordHash);

        if (user is null || !passwordMatches)
            throw new InvalidCredentialsException("E-mail ou senha inválidos.");

        return BuildResponse(user);
    }

    public async Task<CurrentUserDto> GetCurrentUserAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        var user = await userRepository.GetByIdAsync(userId, cancellationToken)
            ?? throw new NotFoundException("Usuário não encontrado.");

        return new CurrentUserDto(user.Id, user.Name, user.Email, user.CreatedAt);
    }

    private AuthResponseDto BuildResponse(User user)
    {
        var generated = tokenService.GenerateToken(user);
        return new AuthResponseDto(generated.Token, generated.ExpiresAt, user.Id, user.Name, user.Email);
    }

    private static void ValidatePassword(string password)
    {
        if (string.IsNullOrEmpty(password) || password.Length < MinimumPasswordLength)
            throw new DomainException($"A senha deve ter pelo menos {MinimumPasswordLength} caracteres.");
    }
}
