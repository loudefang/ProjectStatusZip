using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using ProjectStatus.Data.Entities;

namespace ProjectStatus.Data.Repositories;

public class ReportRepository : IReportRepository
{
    private readonly AppDbContext _db;
    private IDbContextTransaction? _tx;

    public ReportRepository(AppDbContext db) => _db = db;

    public async Task<(IReadOnlyList<Report> Items, int Total)> QueryAsync(RepositoryQuery q, CancellationToken ct)
    {
        var query = _db.Reports.AsNoTracking().AsQueryable();

        if (!string.IsNullOrWhiteSpace(q.Q))
        {
            var s = q.Q.Trim();
            query = query.Where(r =>
                EF.Functions.Like(r.Code, $"%{s}%") ||
                EF.Functions.Like(r.Project, $"%{s}%") ||
                EF.Functions.Like(r.Name, $"%{s}%"));
        }
        if (!string.IsNullOrWhiteSpace(q.Manager))
            query = query.Where(r => r.Manager == q.Manager);
        if (!string.IsNullOrWhiteSpace(q.Week))
            query = query.Where(r => r.Week == q.Week);
        if (q.Status.HasValue)
            query = query.Where(r => r.Status == q.Status.Value);
        // Area and Reviewer are client-side-only concepts today; the columns do not exist.
        // Filters are accepted and ignored on the server so the UI keeps working.

        var total = await query.CountAsync(ct);
        var items = await query
            .OrderByDescending(r => r.CreatedAt)
            .Skip((q.Page - 1) * q.PageSize)
            .Take(q.PageSize)
            .ToListAsync(ct);
        return (items, total);
    }

    public Task<Report?> GetByCodeAsync(string code, CancellationToken ct) =>
        _db.Reports
           .Include(r => r.Epics.OrderBy(e => e.SortOrder))
           .Include(r => r.Pbis.OrderBy(p => p.SortOrder))
           .Include(r => r.TimesheetEntries.OrderBy(t => t.SortOrder))
           .Include(r => r.WeeklyGroups.OrderBy(g => g.SortOrder))
               .ThenInclude(g => g.Items.OrderBy(i => i.SortOrder))
           .FirstOrDefaultAsync(r => r.Code == code, ct);

    public async Task<int> GetMaxNumericCodeAsync(CancellationToken ct)
    {
        // Codes look like "RPT-2088". Pull them and parse in memory —
        // the seed max is <20 rows; this stays fast for expected volumes.
        var codes = await _db.Reports.Select(r => r.Code).ToListAsync(ct);
        var max = 0;
        foreach (var c in codes)
        {
            var dash = c.IndexOf('-');
            if (dash < 0) continue;
            if (int.TryParse(c.AsSpan(dash + 1), out var n) && n > max) max = n;
        }
        return max;
    }

    public Task AddAsync(Report report, CancellationToken ct)
    {
        _db.Reports.Add(report);
        return Task.CompletedTask;
    }

    public Task UpdateAsync(Report report, CancellationToken ct)
    {
        _db.Reports.Update(report);
        return Task.CompletedTask;
    }

    public Task DeleteAsync(Report report, CancellationToken ct)
    {
        _db.Reports.Remove(report);
        return Task.CompletedTask;
    }

    public async Task DeleteManyAsync(IEnumerable<string> codes, CancellationToken ct)
    {
        var set = codes.ToHashSet();
        var rows = await _db.Reports.Where(r => set.Contains(r.Code)).ToListAsync(ct);
        _db.Reports.RemoveRange(rows);
    }

    public Task<int> SaveChangesAsync(CancellationToken ct) => _db.SaveChangesAsync(ct);

    public async Task BeginTransactionAsync(CancellationToken ct)
    {
        _tx = await _db.Database.BeginTransactionAsync(ct);
    }

    public async Task CommitAsync(CancellationToken ct)
    {
        if (_tx is null) return;
        await _tx.CommitAsync(ct);
        await _tx.DisposeAsync();
        _tx = null;
    }
}
