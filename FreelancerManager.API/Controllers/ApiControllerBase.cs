using System.Security.Claims;
using FreelancerManager.Domain.Exceptions;
using Microsoft.AspNetCore.Mvc;

namespace FreelancerManager.API.Controllers;

/// <summary>Base dos controllers autenticados: expõe o id do freelancer do token.</summary>
public abstract class ApiControllerBase : ControllerBase
{
    protected Guid CurrentUserId
    {
        get
        {
            // MapInboundClaims=false mantém "sub"; o fallback cobre
            // tokens/mapeamentos que usam o claim longo de nameidentifier.
            var value = User.FindFirstValue("sub")
                ?? User.FindFirstValue(ClaimTypes.NameIdentifier);

            if (!Guid.TryParse(value, out var userId) || userId == Guid.Empty)
                throw new InvalidCredentialsException("Token inválido.");

            return userId;
        }
    }
}
