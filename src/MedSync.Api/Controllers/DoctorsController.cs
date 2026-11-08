using MediatR;
using MedSync.Application.Commands.Doctors.CreateDoctor;
using MedSync.Application.Commands.Doctors.DeleteDoctor;
using MedSync.Application.Queries.Doctors.GetDoctorById;
using MedSync.Application.Queries.Doctors.GetDoctors;
using MedSync.Contracts.Doctors;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MedSync.Api.Controllers;

[ApiController]
[Route("api/v1/doctors")]
[Authorize]
public class DoctorsController : ControllerBase
{
    private readonly IMediator _mediator;

    public DoctorsController(IMediator mediator) => _mediator = mediator;

    [HttpGet]
    public async Task<IActionResult> GetAll(CancellationToken ct) =>
        Ok(await _mediator.Send(new GetDoctorsQuery(), ct));

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> GetById(Guid id, CancellationToken ct) =>
        Ok(await _mediator.Send(new GetDoctorByIdQuery(id), ct));

    [HttpPost]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Create([FromBody] CreateDoctorRequest req, CancellationToken ct)
    {
        var result = await _mediator.Send(new CreateDoctorCommand(
            req.FirstName, req.LastName, req.Specialization, req.Email, req.Phone), ct);
        return CreatedAtAction(nameof(GetById), new { id = result.Id }, result);
    }

    [HttpDelete("{id:guid}")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Delete(Guid id, CancellationToken ct)
    {
        await _mediator.Send(new DeleteDoctorCommand(id), ct);
        return NoContent();
    }
}
