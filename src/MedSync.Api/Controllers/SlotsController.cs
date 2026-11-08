using MediatR;
using MedSync.Application.Commands.Slots.CreateSlot;
using MedSync.Application.Commands.Slots.DeleteSlot;
using MedSync.Application.Queries.Slots.GetAvailableSlots;
using MedSync.Contracts.Slots;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MedSync.Api.Controllers;

[ApiController]
[Route("api/v1/slots")]
[Authorize]
public class SlotsController : ControllerBase
{
    private readonly IMediator _mediator;

    public SlotsController(IMediator mediator) => _mediator = mediator;

    [HttpGet("available")]
    public async Task<IActionResult> GetAvailable(
        [FromQuery] Guid? doctorId,
        [FromQuery] DateOnly? date,
        CancellationToken ct) =>
        Ok(await _mediator.Send(new GetAvailableSlotsQuery(doctorId, date), ct));

    [HttpPost]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Create([FromBody] CreateSlotRequest req, CancellationToken ct)
    {
        var result = await _mediator.Send(
            new CreateSlotCommand(req.DoctorId, req.StartTime, req.EndTime), ct);
        return StatusCode(201, result);
    }

    [HttpDelete("{id:guid}")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Delete(Guid id, CancellationToken ct)
    {
        await _mediator.Send(new DeleteSlotCommand(id), ct);
        return NoContent();
    }
}
