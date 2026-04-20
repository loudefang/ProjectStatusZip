using ProjectStatus.Data.Entities;

namespace ProjectStatus.Data.Repositories;

public class RepositoryQuery
{
    public string? Q { get; init; }
    public string? Area { get; init; }
    public string? Manager { get; init; }
    public string? Week { get; init; }
    public ReportStatus? Status { get; init; }
    public string? Reviewer { get; init; }
    public int Page { get; init; } = 1;
    public int PageSize { get; init; } = 50;
}

public interface IReportRepository
{
    Task<(IReadOnlyList<Report> Items, int Total)> QueryAsync(RepositoryQuery q, CancellationToken ct);
    Task<Report?> GetByCodeAsync(string code, CancellationToken ct);
    Task<int> GetMaxNumericCodeAsync(CancellationToken ct);
    Task AddAsync(Report report, CancellationToken ct);
    Task UpdateAsync(Report report, CancellationToken ct);
    Task DeleteAsync(Report report, CancellationToken ct);
    Task DeleteManyAsync(IEnumerable<string> codes, CancellationToken ct);
    Task<int> SaveChangesAsync(CancellationToken ct);
    Task BeginTransactionAsync(CancellationToken ct);
    Task CommitAsync(CancellationToken ct);
}
