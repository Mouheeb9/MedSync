using MediatR;
using MedSync.Application.Commands.Auth.Login;
using MedSync.Application.Commands.Auth.RefreshTokens;
using MedSync.Application.Commands.Auth.RegisterClinic;
using MedSync.Contracts.Auth;
using Microsoft.AspNetCore.Mvc;

namespace MedSync.Api.Controllers;

[ApiController]
[Route("api/v1/auth")]
public class AuthController : ControllerBase
{
    private readonly IMediator _mediator;

    public AuthController(IMediator mediator)
    {
        _mediator = mediator;
    }

    [HttpPost("register-clinic")]
    public async Task<IActionResult> RegisterClinic([FromBody] RegisterClinicRequest req, CancellationToken ct)
    {
        var cmd = new RegisterClinicCommand(
            req.ClinicName, req.ClinicEmail, req.ClinicPhone,
            req.AdminFirstName, req.AdminLastName,
            req.AdminEmail, req.AdminPassword);

        var result = await _mediator.Send(cmd, ct);
        return Ok(result);
    }

    [HttpPost("login")]
    public async Task<IActionResult> Login([FromBody] LoginRequest req, CancellationToken ct)
    {
        var result = await _mediator.Send(new LoginCommand(req.Email, req.Password), ct);
        return Ok(result);
    }

    [HttpPost("refresh-token")]
    public async Task<IActionResult> RefreshToken([FromBody] RefreshTokenRequest req, CancellationToken ct)
    {
        var result = await _mediator.Send(new RefreshTokenCommand(req.RefreshToken), ct);
        return Ok(result);
    }
}
