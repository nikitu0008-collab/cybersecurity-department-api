using CybersecurityDepartment.Api.Models;
using CybersecurityDepartment.Api.Services;
using Microsoft.AspNetCore.Mvc;

namespace CybersecurityDepartment.Api.Controllers;

[ApiController]
[Route("api/measures")]
public class MeasuresController : ControllerBase
{
    private readonly MeasureService _service;

    public MeasuresController(MeasureService service)
    {
        _service = service;
    }

    [HttpGet]
    public async Task<ActionResult<List<Measure>>> GetAll(
        [FromQuery] string? status,
        [FromQuery] string? priority,
        [FromQuery] long? employeeId,
        [FromQuery] long? vulnerabilityId)
    {
        return Ok(await _service.GetAllAsync(status, priority, employeeId, vulnerabilityId));
    }

    [HttpGet("{id:long}")]
    public async Task<ActionResult<Measure>> GetById(long id)
    {
        return Ok(await _service.GetByIdAsync(id));
    }

    [HttpPost]
    public async Task<ActionResult<Measure>> Create(Measure measure)
    {
        var created = await _service.CreateAsync(measure);
        return CreatedAtAction(nameof(GetById), new { id = created.Id }, created);
    }

    [HttpPut("{id:long}")]
    public async Task<ActionResult<Measure>> Update(long id, Measure measure)
    {
        return Ok(await _service.UpdateAsync(id, measure));
    }

    [HttpPatch("{id:long}/status")]
    public async Task<ActionResult<Measure>> ChangeStatus(long id, StatusUpdateRequest request)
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
