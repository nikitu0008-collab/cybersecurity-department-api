using CybersecurityDepartment.Api.Models;
using CybersecurityDepartment.Api.Services;
using Microsoft.AspNetCore.Mvc;

namespace CybersecurityDepartment.Api.Controllers;

[ApiController]
[Route("api/vulnerabilities")]
public class VulnerabilitiesController : ControllerBase
{
    private readonly VulnerabilityService _service;

    public VulnerabilitiesController(VulnerabilityService service)
    {
        _service = service;
    }

    [HttpGet]
    public async Task<ActionResult<List<Vulnerability>>> GetAll(
        [FromQuery] string? status,
        [FromQuery] string? severity,
        [FromQuery] long? assetId)
    {
        return Ok(await _service.GetAllAsync(status, severity, assetId));
    }

    [HttpGet("{id:long}")]
    public async Task<ActionResult<Vulnerability>> GetById(long id)
    {
        return Ok(await _service.GetByIdAsync(id));
    }

    [HttpPost]
    public async Task<ActionResult<Vulnerability>> Create(Vulnerability vulnerability)
    {
        var created = await _service.CreateAsync(vulnerability);
        return CreatedAtAction(nameof(GetById), new { id = created.Id }, created);
    }

    [HttpPut("{id:long}")]
    public async Task<ActionResult<Vulnerability>> Update(long id, Vulnerability vulnerability)
    {
        return Ok(await _service.UpdateAsync(id, vulnerability));
    }

    [HttpDelete("{id:long}")]
    public async Task<IActionResult> Delete(long id)
    {
        await _service.DeleteAsync(id);
        return NoContent();
    }
}
