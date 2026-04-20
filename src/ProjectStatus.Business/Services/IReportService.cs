using ProjectStatus.Business.Dtos;

namespace ProjectStatus.Business.Services;

public interface IReportService
{
    Task<PagedResult<ReportListItemDto>> QueryAsync(ReportQuery query, CancellationToken ct);
    Task<ReportDto?> GetByCodeAsync(string code, CancellationToken ct);
    Task<ReportDto>  CreateAsync(CreateReportDto input, CancellationToken ct);
    Task<ReportDto>  UpdateAsync(string code, ReportDto input, CancellationToken ct);
    Task<ReportDto>  ChangeStatusAsync(string code, string statusLabelOrName, CancellationToken ct);
    Task DeleteAsync(string code, CancellationToken ct);
    Task DeleteManyAsync(IEnumerable<string> codes, CancellationToken ct);
}
