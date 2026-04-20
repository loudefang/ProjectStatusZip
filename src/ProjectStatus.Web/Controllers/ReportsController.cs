using Microsoft.AspNetCore.Mvc;
using ProjectStatus.Business.Dtos;
using ProjectStatus.Business.Services;

namespace ProjectStatus.Web.Controllers;

[ApiController]
[Route("api/reports")]
public class ReportsController : ControllerBase
{
    private readonly IReportService _svc;

    public ReportsController(IReportService svc) => _svc = svc;

    [HttpGet]
    public Task<PagedResult<ReportListItemDto>> List([FromQuery] ReportQuery q, CancellationToken ct)
        => _svc.QueryAsync(q, ct);

    [HttpGet("{code}")]
    public async Task<ActionResult<ReportDto>> Get(string code, CancellationToken ct)
    {
        var dto = await _svc.GetByCodeAsync(code, ct);
        return dto is null ? NotFound(new { error = $"Report {code} not found." }) : Ok(dto);
    }

    [HttpPost]
    public async Task<ActionResult<ReportDto>> Create([FromBody] CreateReportDto input, CancellationToken ct)
    {
        var dto = await _svc.CreateAsync(input, ct);
        return CreatedAtAction(nameof(Get), new { code = dto.Code }, dto);
    }

    [HttpPut("{code}")]
    public async Task<ActionResult<ReportDto>> Update(string code, [FromBody] ReportDto input, CancellationToken ct)
    {
        var dto = await _svc.UpdateAsync(code, input, ct);
        return Ok(dto);
    }

    [HttpPatch("{code}/status")]
    public Task<ReportDto> ChangeStatus(string code, [FromBody] ChangeStatusDto body, CancellationToken ct)
        => _svc.ChangeStatusAsync(code, body.Status, ct);

    [HttpDelete("{code}")]
    public async Task<IActionResult> Delete(string code, CancellationToken ct)
    {
        await _svc.DeleteAsync(code, ct);
        return NoContent();
    }

    [HttpDelete]
    public async Task<IActionResult> DeleteMany([FromBody] BatchDeleteDto body, CancellationToken ct)
    {
        await _svc.DeleteManyAsync(body.Codes, ct);
        return NoContent();
    }
}
