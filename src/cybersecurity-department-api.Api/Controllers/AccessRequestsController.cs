using CybersecurityDepartment.Api.Models;
using CybersecurityDepartment.Api.Services;
using Microsoft.AspNetCore.Mvc;

namespace CybersecurityDepartment.Api.Controllers;

[ApiController]
[Route("api/access-requests")]
public class AccessRequestsController : ControllerBase
{
    private readonly AccessRequestService _service;

    public AccessRequestsController(AccessRequestService service)
    {
        _service = service;
    }

    [HttpGet]
    public async Task<ActionResult<List<AccessRequest>>> GetAll(
        [FromQuery] string? status,
        [FromQuery] long? employeeId,
        [FromQuery] long? assetId,
        [FromQuery] string? accessLevel)
    {
        return Ok(await _service.GetAllAsync(status, employeeId, assetId, accessLevel));
    }

    [HttpGet("{id:long}")]
    public async Task<ActionResult<AccessRequest>> GetById(long id)
    {
        return Ok(await _service.GetByIdAsync(id));
    }

    [HttpPost]
    public async Task<ActionResult<AccessRequest>> Create(AccessRequest request)
    {
        var created = await _service.CreateAsync(request);
        return CreatedAtAction(nameof(GetById), new { id = created.Id }, created);
    }

    [HttpPut("{id:long}")]
    public async Task<ActionResult<AccessRequest>> Update(long id, AccessRequest request)
    {
        return Ok(await _service.UpdateAsync(id, request));
    }

    [HttpPatch("{id:long}/status")]
    public async Task<ActionResult<AccessRequest>> ChangeStatus(long id, StatusUpdateRequest request)
    {
        return Ok(await _service.ChangeStatusAsync(id, request));
    }

    [HttpDelete("{id:long}")]
    public async Task<IActionResult> Delete(long id)
    {
        await _service.DeleteAsync(id);
        return NoContent();
    }
}
