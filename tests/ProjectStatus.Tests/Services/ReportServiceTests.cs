using FluentAssertions;
using ProjectStatus.Business.Dtos;
using ProjectStatus.Business.Exceptions;
using ProjectStatus.Business.Mapping;
using ProjectStatus.Business.Services;
using ProjectStatus.Business.Validation;
using ProjectStatus.Data;
using ProjectStatus.Data.Entities;
using ProjectStatus.Data.Repositories;

namespace ProjectStatus.Tests.Services;

public class ReportServiceTests : IClassFixture<SqliteFixture>
{
    private readonly SqliteFixture _fx;

    public ReportServiceTests(SqliteFixture fx) => _fx = fx;

    private (IReportService svc, AppDbContext db) NewSvc()
    {
        var db = _fx.NewContext();
        var repo = new ReportRepository(db);
        var svc = new ReportService(
            repo,
            new CreateReportValidator(),
            new ReportValidator());
        return (svc, db);
    }

    [Fact]
    public async Task Create_assigns_code_2088_when_no_rows_exist()
    {
        var (svc, db) = NewSvc();
        await db.Database.EnsureCreatedAsync();

        var dto = await svc.CreateAsync(new CreateReportDto
        {
            Project = "Network Change Plan - North Region",
            Name    = "NCP North - W16",
            Week    = "2026 W16 (04/12/2026 - 04/18/2026)",
        }, CancellationToken.None);

        dto.Code.Should().Be("RPT-2088");
        dto.Manager.Should().Be("Louis Lou");
        dto.Status.Should().Be("Draft");
        dto.General.ProjectName.Should().Be("Network Change Plan - North Region");
        dto.Epics.Should().BeEmpty();
    }

    [Fact]
    public async Task Create_assigns_next_code_after_existing_max()
    {
        var (svc, db) = NewSvc();
        db.Reports.Add(new Report { Code = "RPT-2099", Project = "x", Name = "x", Week = "x", Manager = "x" });
        await db.SaveChangesAsync();

        var dto = await svc.CreateAsync(new CreateReportDto
        {
            Project = "p", Name = "n", Week = "w"
        }, CancellationToken.None);
        dto.Code.Should().Be("RPT-2100");
    }

    [Fact]
    public async Task Update_round_trips_children_and_recomputes_totals()
    {
        var (svc, _) = NewSvc();

        var created = await svc.CreateAsync(new CreateReportDto
        {
            Project = "p", Name = "n", Week = "w"
        }, CancellationToken.None);

        created.Epics.Add(new EpicDto { Id = "EP-1", Title = "Epic A", Effort = 10 });
        created.SprintTimesheet.Add(new TimesheetEntryDto { Task = "Dev", Resource = "A", Hours = 8 });
        created.SprintTimesheet.Add(new TimesheetEntryDto { Task = "QA",  Resource = "B", Hours = 4 });
        created.WeeklyPBI.Add(new WeeklyGroupDto
        {
            Title = "Grp", Open = true,
            Items =
            {
                new WeeklyItemDto { Name = "i1", Hours = 2 },
                new WeeklyItemDto { Name = "i2", Hours = 3 },
            }
        });

        var updated = await svc.UpdateAsync(created.Code, created, CancellationToken.None);

        updated.Epics.Should().ContainSingle(e => e.Id == "EP-1" && e.Title == "Epic A");
        updated.Overview.TotalHours.Should().Be(12);
        updated.WeeklyPBI.Single().Total.Should().Be(5);

        // Round-trip from DB
        var reloaded = await svc.GetByCodeAsync(created.Code, CancellationToken.None);
        reloaded!.SprintTimesheet.Should().HaveCount(2);
        reloaded.WeeklyPBI.Single().Items.Should().HaveCount(2);
    }

    [Fact]
    public async Task Status_transitions_follow_graph()
    {
        var (svc, _) = NewSvc();
        var r = await svc.CreateAsync(new CreateReportDto { Project = "p", Name = "n", Week = "w" }, default);

        // Draft → PendingTeamMember OK
        var r2 = await svc.ChangeStatusAsync(r.Code, "Pending Team Member Submission", default);
        r2.Status.Should().Be("Pending Team Member Submission");

        // PendingTeamMember → Approved NOT OK
        var act = () => svc.ChangeStatusAsync(r.Code, "Approved", default);
        await act.Should().ThrowAsync<ValidationException>();

        // PendingTeamMember → PendingPmReview OK
        var r3 = await svc.ChangeStatusAsync(r.Code, "Pending Project Manager Review", default);
        r3.Status.Should().Be("Pending Project Manager Review");

        // PendingPmReview → Approved OK
        var r4 = await svc.ChangeStatusAsync(r.Code, "Approved", default);
        r4.Status.Should().Be("Approved");

        // Approved → Draft (reopen) OK
        var r5 = await svc.ChangeStatusAsync(r.Code, "Draft", default);
        r5.Status.Should().Be("Draft");
    }

    [Fact]
    public async Task Create_rejects_missing_project()
    {
        var (svc, _) = NewSvc();
        var act = () => svc.CreateAsync(new CreateReportDto { Project = "", Name = "n", Week = "w" }, default);
        await act.Should().ThrowAsync<ValidationException>();
    }

    [Fact]
    public async Task Get_by_unknown_code_returns_null()
    {
        var (svc, _) = NewSvc();
        var dto = await svc.GetByCodeAsync("RPT-9999", default);
        dto.Should().BeNull();
    }

    [Fact]
    public async Task DeleteMany_removes_specified_codes_ignores_unknown()
    {
        var (svc, _) = NewSvc();
        var a = await svc.CreateAsync(new CreateReportDto { Project = "p", Name = "a", Week = "w" }, default);
        var b = await svc.CreateAsync(new CreateReportDto { Project = "p", Name = "b", Week = "w" }, default);

        await svc.DeleteManyAsync(new[] { a.Code, "RPT-9999" }, default);

        (await svc.GetByCodeAsync(a.Code, default)).Should().BeNull();
        (await svc.GetByCodeAsync(b.Code, default)).Should().NotBeNull();
    }

    [Fact]
    public async Task Query_filters_by_manager_and_week()
    {
        var (svc, db) = NewSvc();
        db.Reports.AddRange(
            new Report { Code="RPT-1", Project="p", Name="a", Week="W1", Manager="Alice", CreatedAt = DateTime.UtcNow },
            new Report { Code="RPT-2", Project="p", Name="b", Week="W2", Manager="Bob",   CreatedAt = DateTime.UtcNow },
            new Report { Code="RPT-3", Project="p", Name="c", Week="W1", Manager="Alice", CreatedAt = DateTime.UtcNow }
        );
        await db.SaveChangesAsync();

        var result = await svc.QueryAsync(new ReportQuery { Manager = "Alice", Week = "W1" }, default);
        result.Total.Should().Be(2);
        result.Items.Should().OnlyContain(i => i.Manager == "Alice" && i.Week == "W1");
    }
}
