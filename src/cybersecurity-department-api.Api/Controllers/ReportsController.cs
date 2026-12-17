using CybersecurityDepartment.Api.Services;
using Microsoft.AspNetCore.Mvc;

namespace CybersecurityDepartment.Api.Controllers;

[ApiController]
[Route("api/reports")]
public class ReportsController : ControllerBase
{
    private readonly ReportService _service;

    public ReportsController(ReportService service)
    {
        _service = service;
    }

    [HttpGet("open-vulnerabilities")]
    public async Task<ActionResult<List<Dictionary<string, object?>>>> GetOpenVulnerabilities()
    {
        return Ok(await _service.GetOpenVulnerabilitiesAsync());
    }

    [HttpGet("incidents-by-status")]
    public async Task<ActionResult<List<Dictionary<string, object?>>>> GetIncidentsByStatus(
        [FromQuery] DateOnly? from,
        [FromQuery] DateOnly? to)
    {
        return Ok(await _service.GetIncidentsByStatusAsync(from, to));
    }

    [HttpGet("overdue-measures")]
    public async Task<ActionResult<List<Dictionary<string, object?>>>> GetOverdueMeasures()
    {
        return Ok(await _service.GetOverdueMeasuresAsync());
    }

    [HttpGet("critical-assets")]
    public async Task<ActionResult<List<Dictionary<string, object?>>>> GetCriticalAssets()
    {
        return Ok(await _service.GetCriticalAssetsAsync());
    }

    [HttpGet("employee-workload")]
    public async Task<ActionResult<List<Dictionary<string, object?>>>> GetEmployeeWorkload()
    {
        return Ok(await _service.GetEmployeeWorkloadAsync());
    }

    [HttpGet("active-accesses")]
    public async Task<ActionResult<List<Dictionary<string, object?>>>> GetActiveAccesses()
    {
        return Ok(await _service.GetActiveAccessesAsync());
    }

    [HttpGet("audits-by-result")]
    public async Task<ActionResult<List<Dictionary<string, object?>>>> GetAuditsByResult(
        [FromQuery] DateOnly? from,
        [FromQuery] DateOnly? to)
    {
        return Ok(await _service.GetAuditsByResultAsync(from, to));
    }
}
