namespace FreelancerManager.Domain.Exceptions;

/// <summary>
/// Exceção lançada quando um recurso referenciado não existe
/// (ex: criar um contrato para um cliente inexistente).
/// Deve ser mapeada para HTTP 404 pelo middleware global na camada API.
/// </summary>
public sealed class NotFoundException(string message) : Exception(message);
