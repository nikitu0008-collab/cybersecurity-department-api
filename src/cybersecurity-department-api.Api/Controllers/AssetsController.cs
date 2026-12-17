using CybersecurityDepartment.Api.Models;
using CybersecurityDepartment.Api.Services;
using Microsoft.AspNetCore.Mvc;

namespace CybersecurityDepartment.Api.Controllers;

[ApiController]
[Route("api/assets")]
public class AssetsController : ControllerBase
{
    private readonly AssetService _service;

    public AssetsController(AssetService service)
    {
        _service = service;
    }

    [HttpGet]
    public async Task<ActionResult<List<Asset>>> GetAll(
        [FromQuery] string? type,
        [FromQuery] string? criticality,
        [FromQuery] string? search)
    {
        return Ok(await _service.GetAllAsync(type, criticality, search));
    }

    [HttpGet("{id:long}")]
    public async Task<ActionResult<Asset>> GetById(long id)
    {
        return Ok(await _service.GetByIdAsync(id));
    }

    [HttpPost]
    public async Task<ActionResult<Asset>> Create(Asset asset)
    {
        var created = await _service.CreateAsync(asset);
        return CreatedAtAction(nameof(GetById), new { id = created.Id }, created);
    }

    [HttpPut("{id:long}")]
    public async Task<ActionResult<Asset>> Update(long id, Asset asset)
    {
        return Ok(await _service.UpdateAsync(id, asset));
    }

    [HttpDelete("{id:long}")]
    public async Task<IActionResult> Delete(long id)
    {
        await _service.DeleteAsync(id);
        return NoContent();
    }
}
