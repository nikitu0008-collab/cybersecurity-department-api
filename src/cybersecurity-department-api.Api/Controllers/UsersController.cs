using CybersecurityDepartment.Api.Exceptions;
using CybersecurityDepartment.Api.Models;
using CybersecurityDepartment.Api.Services;
using Microsoft.AspNetCore.Mvc;

namespace CybersecurityDepartment.Api.Controllers;

[ApiController]
[Route("api/users")]
public class UsersController : ControllerBase
{
    private readonly AuthService _service;
    private readonly SessionService _sessions;

    public UsersController(AuthService service, SessionService sessions)
    {
        _service = service;
        _sessions = sessions;
    }

    [HttpGet]
    public async Task<ActionResult<List<UserResponse>>> GetAll()
    {
        return Ok(await _service.GetUsersAsync(CurrentUser()));
    }

    [HttpPatch("{id:long}/role")]
    public async Task<ActionResult<UserResponse>> ChangeRole(long id, RoleUpdateRequest request)
    {
        return Ok(await _service.ChangeRoleAsync(id, request.Role, CurrentUser()));
    }

    [HttpDelete("{id:long}")]
    public async Task<IActionResult> Delete(long id)
    {
        await _service.DeleteUserAsync(id, CurrentUser());
        return NoContent();
    }

    private UserResponse CurrentUser()
    {
        var header = Request.Headers.Authorization.ToString();
        var token = header.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase)
            ? header["Bearer ".Length..].Trim()
            : null;
        var user = _sessions.GetUser(token);
        if (user == null)
        {
            throw new UnauthorizedException("Требуется вход в систему");
        }

        return user;
    }
}
