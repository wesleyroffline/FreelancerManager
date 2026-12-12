namespace FreelancerManager.Domain.Exceptions;

/// <summary>
/// Exceção lançada quando a operação conflita com o estado atual
/// (ex: excluir um cliente com contratos ativos).
/// Deve ser mapeada para HTTP 409 pelo middleware global na camada API.
/// </summary>
public sealed class ConflictException(string message) : Exception(message);
