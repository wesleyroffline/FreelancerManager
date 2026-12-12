namespace FreelancerManager.Domain.Exceptions;

/// <summary>
/// Credenciais de login inválidas. A mensagem é propositalmente
/// genérica para não revelar se o e-mail existe ou se a senha errou.
/// Deve ser mapeada para HTTP 401 pelo middleware global na camada API.
/// </summary>
public sealed class InvalidCredentialsException(string message) : Exception(message);
