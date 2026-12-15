using Microsoft.AspNetCore.Mvc;
using StokSiparis.Contracts;
using StokSiparis.Core.Services;

namespace StokSiparis.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class OrdersController(OrderService orders) : ControllerBase
{
    /// <summary>Siparişleri listeler. status: Pending, Preparing, Shipped, Cancelled</summary>
    [HttpGet]
    public Task<List<OrderListItemDto>> GetAll(OrderStatus? status, int? dealerId, CancellationToken ct = default) =>
        orders.GetAllAsync(status, dealerId, ct);

    [HttpGet("{id:int}")]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public Task<OrderDto> GetById(int id, CancellationToken ct) => orders.GetByIdAsync(id, ct);

    [HttpPost]
    [ProducesResponseType(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<OrderDto>> Create(CreateOrderRequest request, CancellationToken ct)
    {
        var created = await orders.CreateAsync(request, ct);
        return CreatedAtAction(nameof(GetById), new { id = created.Id }, created);
    }

    /// <summary>Durum değiştirir. Shipped (Gönderildi) olunca stok düşer; stok yetmezse 409 döner.</summary>
    [HttpPut("{id:int}/status")]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public Task<OrderDto> ChangeStatus(int id, ChangeOrderStatusRequest request, CancellationToken ct) =>
        orders.ChangeStatusAsync(id, request.Status, ct);

    [HttpDelete("{id:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Delete(int id, CancellationToken ct)
    {
        await orders.DeleteAsync(id, ct);
        return NoContent();
    }
}
