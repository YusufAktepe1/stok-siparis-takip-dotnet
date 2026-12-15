using Microsoft.AspNetCore.Mvc;
using StokSiparis.Contracts;
using StokSiparis.Core.Services;

namespace StokSiparis.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class DealersController(DealerService dealers) : ControllerBase
{
    [HttpGet]
    public Task<List<DealerDto>> GetAll(string? search, bool includeInactive = false, CancellationToken ct = default) =>
        dealers.GetAllAsync(search, includeInactive, ct);

    [HttpGet("{id:int}")]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public Task<DealerDto> GetById(int id, CancellationToken ct) => dealers.GetByIdAsync(id, ct);

    [HttpPost]
    [ProducesResponseType(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<DealerDto>> Create(DealerSaveRequest request, CancellationToken ct)
    {
        var created = await dealers.CreateAsync(request, ct);
        return CreatedAtAction(nameof(GetById), new { id = created.Id }, created);
    }

    [HttpPut("{id:int}")]
    public Task<DealerDto> Update(int id, DealerSaveRequest request, CancellationToken ct) =>
        dealers.UpdateAsync(id, request, ct);

    [HttpDelete("{id:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Delete(int id, CancellationToken ct)
    {
        await dealers.DeleteAsync(id, ct);
        return NoContent();
    }
}
