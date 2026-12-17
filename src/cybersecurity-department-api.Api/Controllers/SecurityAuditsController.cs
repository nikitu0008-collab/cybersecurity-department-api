using CybersecurityDepartment.Api.Models;
using CybersecurityDepartment.Api.Services;
using Microsoft.AspNetCore.Mvc;

namespace CybersecurityDepartment.Api.Controllers;

[ApiController]
[Route("api/security-audits")]
public class SecurityAuditsController : ControllerBase
{
    private readonly SecurityAuditService _service;

    public SecurityAuditsController(SecurityAuditService service)
    {
        _service = service;
    }

    [HttpGet]
    public async Task<ActionResult<List<SecurityAudit>>> GetAll(
        [FromQuery] string? status,
        [FromQuery] string? auditType,
        [FromQuery] long? assetId,
        [FromQuery] long? auditorId)
    {
        return Ok(await _service.GetAllAsync(status, auditType, assetId, auditorId));
    }

    [HttpGet("{id:long}")]
    public async Task<ActionResult<SecurityAudit>> GetById(long id)
    {
        return Ok(await _service.GetByIdAsync(id));
    }

    [HttpPost]
    public async Task<ActionResult<SecurityAudit>> Create(SecurityAudit audit)
    {
        var created = await _service.CreateAsync(audit);
        return CreatedAtAction(nameof(GetById), new { id = created.Id }, created);
    }

    [HttpPut("{id:long}")]
    public async Task<ActionResult<SecurityAudit>> Update(long id, SecurityAudit audit)
    {
        return Ok(await _service.UpdateAsync(id, audit));
    }

    [HttpPatch("{id:long}/status")]
    public async Task<ActionResult<SecurityAudit>> ChangeStatus(long id, StatusUpdateRequest request)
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
