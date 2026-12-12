using FreelancerManager.Application.DTOs;
using FreelancerManager.Application.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace FreelancerManager.API.Controllers;

[ApiController]
[Authorize]
[Route("api/[controller]")]
public sealed class ContractsController(IContractService service) : ApiControllerBase
{
    [HttpPost]
    public async Task<IActionResult> Create([FromBody] CreateContractRequestDto request, CancellationToken cancellationToken)
    {
        var contract = await service.CreateAsync(CurrentUserId, request, cancellationToken);
        return CreatedAtAction(nameof(GetById), new { id = contract.Id }, contract);
    }

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> GetById(Guid id, CancellationToken cancellationToken)
    {
        var contract = await service.GetByIdAsync(CurrentUserId, id, cancellationToken);
        return contract is null ? NotFound() : Ok(contract);
    }

    [HttpGet]
    public async Task<IActionResult> GetAll(CancellationToken cancellationToken)
    {
        var contracts = await service.GetAllAsync(CurrentUserId, cancellationToken);
        return Ok(contracts);
    }

    [HttpPut("{id:guid}/complete")]
    public async Task<IActionResult> Complete(Guid id, CancellationToken cancellationToken)
    {
        var contract = await service.CompleteAsync(CurrentUserId, id, cancellationToken);
        return Ok(contract);
    }

    [HttpPut("{id:guid}/cancel")]
    public async Task<IActionResult> Cancel(Guid id, CancellationToken cancellationToken)
    {
        var contract = await service.CancelAsync(CurrentUserId, id, cancellationToken);
        return Ok(contract);
    }
}
