using CybersecurityDepartment.Api.Models;
using CybersecurityDepartment.Api.Services;
using Microsoft.AspNetCore.Mvc;

namespace CybersecurityDepartment.Api.Controllers;

[ApiController]
[Route("api/auth")]
public class AuthController : ControllerBase
{
    private readonly AuthService _service;
    private readonly SessionService _sessions;

    public AuthController(AuthService service, SessionService sessions)
    {
        _service = service;
        _sessions = sessions;
    }

    [HttpPost("register")]
    public async Task<ActionResult<AuthResponse>> Register(RegisterRequest request)
    {
        var result = await _service.RegisterAsync(request);
        return StatusCode(StatusCodes.Status201Created, result);
    }

    [HttpPost("login")]
    public async Task<ActionResult<AuthResponse>> Login(LoginRequest request)
    {
        return Ok(await _service.LoginAsync(request));
    }

    [HttpPost("logout")]
    public IActionResult Logout()
    {
        _sessions.Remove(ReadToken());
        return NoContent();
    }

    [HttpGet("me")]
    public ActionResult<UserResponse> Me()
    {
        var user = _sessions.GetUser(ReadToken());
        if (user == null)
        {
            return Unauthorized(new ProblemDetails { Title = "Ошибка авторизации", Detail = "Требуется вход в систему", Status = 401 });
        }

        return Ok(user);
    }

    private string? ReadToken()
    {
        var header = Request.Headers.Authorization.ToString();
        if (header.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase))
        {
            return header["Bearer ".Length..].Trim();
        }

        return null;
    }
}
