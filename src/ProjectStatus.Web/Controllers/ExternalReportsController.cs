using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ProjectStatus.Business.Dtos;
using ProjectStatus.Business.Services;

namespace ProjectStatus.Web.Controllers;

[ApiController]
[Route("api/external/reports")]
[Authorize]
public class ExternalReportsController : ControllerBase
{
    private readonly IReportService _svc;

    public ExternalReportsController(IReportService svc) => _svc = svc;

    [HttpGet]
    [Authorize(Policy = "reports.read")]
    public Task<PagedResult<ReportListItemDto>> List([FromQuery] ReportQuery q, CancellationToken ct)
        => _svc.QueryAsync(q, ct);

    [HttpGet("{code}")]
    [Authorize(Policy = "reports.read")]
    public async Task<ActionResult<ReportDto>> Get(string code, CancellationToken ct)
    {
        var dto = await _svc.GetByCodeAsync(code, ct);
        return dto is null ? NotFound(new { error = $"Report {code} not found." }) : Ok(dto);
    }

    [HttpPost]
    [Authorize(Policy = "reports.write")]
    public async Task<ActionResult<ReportDto>> Create([FromBody] CreateReportDto input, CancellationToken ct)
    {
        var dto = await _svc.CreateAsync(input, ct);
        return CreatedAtAction(nameof(Get), new { code = dto.Code }, dto);
    }

    [HttpPut("{code}")]
    [Authorize(Policy = "reports.write")]
    public async Task<ActionResult<ReportDto>> Update(string code, [FromBody] ReportDto input, CancellationToken ct)
    {
        var dto = await _svc.UpdateAsync(code, input, ct);
        return Ok(dto);
    }

    [HttpPatch("{code}/status")]
    [Authorize(Policy = "reports.write")]
    public Task<ReportDto> ChangeStatus(string code, [FromBody] ChangeStatusDto body, CancellationToken ct)
        => _svc.ChangeStatusAsync(code, body.Status, ct);

    // Deliberately no DELETE endpoints — external clients are read/create/update only.
}
