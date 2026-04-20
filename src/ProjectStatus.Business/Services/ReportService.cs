using FluentValidation;
using ProjectStatus.Business.Dtos;
using ProjectStatus.Business.Exceptions;
using ProjectStatus.Business.Mapping;
using ProjectStatus.Data.Entities;
using ProjectStatus.Data.Repositories;
using FVException = FluentValidation.ValidationException;
using BizException = ProjectStatus.Business.Exceptions.ValidationException;

namespace ProjectStatus.Business.Services;

public class ReportService : IReportService
{
    private const string DefaultManager = "Louis Lou";

    private readonly IReportRepository _repo;
    private readonly IValidator<CreateReportDto> _createValidator;
    private readonly IValidator<ReportDto> _updateValidator;

    public ReportService(
        IReportRepository repo,
        IValidator<CreateReportDto> createValidator,
        IValidator<ReportDto> updateValidator)
    {
        _repo = repo;
        _createValidator = createValidator;
        _updateValidator = updateValidator;
    }

    public async Task<PagedResult<ReportListItemDto>> QueryAsync(ReportQuery q, CancellationToken ct)
    {
        ReportStatus? status = null;
        if (!string.IsNullOrWhiteSpace(q.Status) && StatusLabels.TryParse(q.Status, out var parsed))
            status = parsed;

        var repoQ = new RepositoryQuery
        {
            Q = q.Q, Area = q.Area, Manager = q.Manager, Week = q.Week,
            Status = status, Reviewer = q.Reviewer,
            Page = Math.Max(1, q.Page), PageSize = Math.Clamp(q.PageSize, 1, 200),
        };
        var (items, total) = await _repo.QueryAsync(repoQ, ct);
        return new PagedResult<ReportListItemDto>
        {
            Items = items.Select(ReportMapper.ToListItem).ToList(),
            Total = total, Page = repoQ.Page, PageSize = repoQ.PageSize,
        };
    }

    public async Task<ReportDto?> GetByCodeAsync(string code, CancellationToken ct)
    {
        var r = await _repo.GetByCodeAsync(code, ct);
        return r is null ? null : ReportMapper.ToDto(r);
    }

    public async Task<ReportDto> CreateAsync(CreateReportDto input, CancellationToken ct)
    {
        await ValidateAsync(_createValidator, input, ct);

        await _repo.BeginTransactionAsync(ct);

        var max = await _repo.GetMaxNumericCodeAsync(ct);
        var nextNum = Math.Max(max, 2087) + 1;

        var now = DateTime.UtcNow;
        var r = new Report
        {
            Code = $"RPT-{nextNum}",
            Project = input.Project,
            Name = input.Name,
            Week = input.Week,
            Manager = DefaultManager,
            Status = ReportStatus.Draft,
            CreatedAt = now,
            UpdatedAt = now,
            ProjectName = input.Project,
        };
        await _repo.AddAsync(r, ct);
        await _repo.SaveChangesAsync(ct);
        await _repo.CommitAsync(ct);

        return ReportMapper.ToDto(r);
    }

    public async Task<ReportDto> UpdateAsync(string code, ReportDto input, CancellationToken ct)
    {
        await ValidateAsync(_updateValidator, input, ct);

        var r = await _repo.GetByCodeAsync(code, ct)
            ?? throw new NotFoundException($"Report {code} not found.");

        await _repo.BeginTransactionAsync(ct);

        ReportMapper.ApplyDtoToEntity(input, r);
        // Recompute derived totals server-side.
        r.TotalHours = r.TimesheetEntries.Sum(t => t.Hours);
        r.UpdatedAt  = DateTime.UtcNow;

        await _repo.UpdateAsync(r, ct);
        await _repo.SaveChangesAsync(ct);
        await _repo.CommitAsync(ct);

        return ReportMapper.ToDto(r);
    }

    public async Task<ReportDto> ChangeStatusAsync(string code, string statusLabelOrName, CancellationToken ct)
    {
        var r = await _repo.GetByCodeAsync(code, ct)
            ?? throw new NotFoundException($"Report {code} not found.");

        if (!StatusLabels.TryParse(statusLabelOrName, out var target))
            throw new BizException(new[] { ("status", $"Unknown status '{statusLabelOrName}'.") });

        if (!IsTransitionAllowed(r.Status, target))
            throw new BizException(new[] { ("status", $"Cannot transition from {r.Status} to {target}.") });

        r.Status = target;
        r.UpdatedAt = DateTime.UtcNow;
        await _repo.UpdateAsync(r, ct);
        await _repo.SaveChangesAsync(ct);
        return ReportMapper.ToDto(r);
    }

    public async Task DeleteAsync(string code, CancellationToken ct)
    {
        var r = await _repo.GetByCodeAsync(code, ct)
            ?? throw new NotFoundException($"Report {code} not found.");
        await _repo.DeleteAsync(r, ct);
        await _repo.SaveChangesAsync(ct);
    }

    public async Task DeleteManyAsync(IEnumerable<string> codes, CancellationToken ct)
    {
        await _repo.DeleteManyAsync(codes, ct);
        await _repo.SaveChangesAsync(ct);
    }

    private static bool IsTransitionAllowed(ReportStatus from, ReportStatus to)
    {
        if (to == ReportStatus.Draft) return true; // reopen always allowed
        return (from, to) switch
        {
            (ReportStatus.Draft,             ReportStatus.PendingTeamMember) => true,
            (ReportStatus.PendingTeamMember, ReportStatus.PendingPmReview)   => true,
            (ReportStatus.PendingPmReview,   ReportStatus.Approved)          => true,
            _ => false,
        };
    }

    private static async Task ValidateAsync<T>(IValidator<T> v, T input, CancellationToken ct)
    {
        var result = await v.ValidateAsync(input, ct);
        if (!result.IsValid)
        {
            throw new BizException(
                result.Errors.Select(e => (e.PropertyName, e.ErrorMessage)));
        }
    }
}
