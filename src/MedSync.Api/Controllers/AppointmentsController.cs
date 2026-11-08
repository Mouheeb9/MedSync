using MediatR;
using MedSync.Application.Commands.Appointments.BookAppointment;
using MedSync.Application.Commands.Appointments.CancelAppointment;
using MedSync.Application.Queries.Appointments.GetAppointmentById;
using MedSync.Application.Queries.Appointments.GetAppointments;
using MedSync.Contracts.Appointments;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MedSync.Api.Controllers;

[ApiController]
[Route("api/v1/appointments")]
[Authorize]
public class AppointmentsController : ControllerBase
{
    private readonly IMediator _mediator;

    public AppointmentsController(IMediator mediator) => _mediator = mediator;

    [HttpGet]
    public async Task<IActionResult> GetAll(CancellationToken ct) =>
        Ok(await _mediator.Send(new GetAppointmentsQuery(), ct));

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> GetById(Guid id, CancellationToken ct) =>
        Ok(await _mediator.Send(new GetAppointmentByIdQuery(id), ct));

    [HttpPost]
    public async Task<IActionResult> Book([FromBody] BookAppointmentRequest req, CancellationToken ct)
    {
        var result = await _mediator.Send(
            new BookAppointmentCommand(req.PatientId, req.DoctorId, req.SlotId), ct);
        return CreatedAtAction(nameof(GetById), new { id = result.Id }, result);
    }

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Cancel(Guid id, CancellationToken ct)
    {
        await _mediator.Send(new CancelAppointmentCommand(id), ct);
        return NoContent();
    }
}
