using CybersecurityDepartment.Api.Models;
using CybersecurityDepartment.Api.Services;
using Microsoft.AspNetCore.Mvc;

namespace CybersecurityDepartment.Api.Controllers;

[ApiController]
[Route("api/incidents")]
public class IncidentsController : ControllerBase
{
    private readonly IncidentService _service;

    public IncidentsController(IncidentService service)
    {
        _service = service;
    }

    [HttpGet]
    public async Task<ActionResult<List<Incident>>> GetAll(
        [FromQuery] string? status,
        [FromQuery] string? severity,
        [FromQuery] long? assetId,
        [FromQuery] long? employeeId)
    {
        return Ok(await _service.GetAllAsync(status, severity, assetId, employeeId));
    }

    [HttpGet("{id:long}")]
    public async Task<ActionResult<Incident>> GetById(long id)
    {
        return Ok(await _service.GetByIdAsync(id));
    }

    [HttpPost]
    public async Task<ActionResult<Incident>> Create(Incident incident)
    {
        var created = await _service.CreateAsync(incident);
        return CreatedAtAction(nameof(GetById), new { id = created.Id }, created);
    }

    [HttpPut("{id:long}")]
    public async Task<ActionResult<Incident>> Update(long id, Incident incident)
    {
        return Ok(await _service.UpdateAsync(id, incident));
    }

    [HttpPatch("{id:long}/status")]
    public async Task<ActionResult<Incident>> ChangeStatus(long id, StatusUpdateRequest request)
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
