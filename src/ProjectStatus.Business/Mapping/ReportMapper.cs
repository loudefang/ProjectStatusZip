using System.Globalization;
using ProjectStatus.Business.Dtos;
using ProjectStatus.Data.Entities;

namespace ProjectStatus.Business.Mapping;

public static class ReportMapper
{
    private const string CreatedFormat = "MM/dd/yyyy HH:mm";

    public static ReportListItemDto ToListItem(Report r) => new()
    {
        Code    = r.Code,
        Project = r.Project,
        Name    = r.Name,
        Week    = r.Week,
        Manager = r.Manager,
        Status  = StatusLabels.ToLabel(r.Status),
        Created = r.CreatedAt.ToLocalTime().ToString(CreatedFormat, CultureInfo.InvariantCulture),
    };

    public static ReportDto ToDto(Report r) => new()
    {
        Code    = r.Code,
        Project = r.Project,
        Name    = r.Name,
        Week    = r.Week,
        Manager = r.Manager,
        Status  = StatusLabels.ToLabel(r.Status),
        Created = r.CreatedAt.ToLocalTime().ToString(CreatedFormat, CultureInfo.InvariantCulture),
        General = new GeneralDto
        {
            ProjectName = r.ProjectName, ProjectManager = r.ProjectManager,
            ProjectStart = r.ProjectStart, ProjectEnd = r.ProjectEnd,
            ReportYear = r.ReportYear, ReportWeek = r.ReportWeek,
            WeekStart = r.WeekStart, WeekEnd = r.WeekEnd,
            ClientName = r.ClientName, Summary = r.Summary,
        },
        Overview = new OverviewDto
        {
            Status = r.OverviewStatus,
            ApprovedBudget = r.ApprovedBudget,
            CurrentBudget = r.CurrentBudget,
            TotalHours = r.TotalHours,
            Overrun = r.OverrunHours,
            Progress = r.ProgressPercent,
        },
        Sprint = new SprintDto
        {
            Status = r.SprintStatus, Progress = r.SprintProgress,
            Capacity = r.SprintCapacity, Estimate = r.SprintEstimate,
            Actual = r.SprintActual,
            Start = r.SprintStart, End = r.SprintEnd,
        },
        Epics = r.Epics.Select(e => new EpicDto
        {
            Id = e.EpicId, Title = e.Title, Status = e.Status,
            Effort = e.Effort, Actual = e.Actual, Remaining = e.Remaining
        }).ToList(),
        Pbis = r.Pbis.Select(p => new PbiDto
        {
            Id = p.PbiId, Name = p.Name, Status = p.Status,
            Est = p.Est, Actual = p.Actual, Remaining = p.Remaining
        }).ToList(),
        SprintTimesheet = r.TimesheetEntries.Select(t => new TimesheetEntryDto
        {
            Task = t.Task, Resource = t.Resource, Hours = t.Hours, Desc = t.Description
        }).ToList(),
        WeeklyPBI = r.WeeklyGroups.Select(g => new WeeklyGroupDto
        {
            Title = g.Title, Open = g.IsOpen, Total = g.Total,
            Items = g.Items.Select(i => new WeeklyItemDto { Name = i.Name, Hours = i.Hours }).ToList(),
        }).ToList(),
    };

    // Copies editor-supplied fields from DTO onto the tracked entity.
    // List-view metadata (Project, Name, Week) and server-owned fields
    // (Code, Manager, Status, CreatedAt) are *not* overwritten here.
    public static void ApplyDtoToEntity(ReportDto dto, Report r)
    {
        // List metadata: Project / Name / Week are editable from the editor header (General).
        // Sync them from General so Browse stays consistent.
        r.Project        = dto.Project;
        r.Name           = dto.Name;
        r.Week           = dto.Week;

        r.ProjectName    = dto.General.ProjectName;
        r.ProjectManager = dto.General.ProjectManager;
        r.ProjectStart   = dto.General.ProjectStart;
        r.ProjectEnd     = dto.General.ProjectEnd;
        r.ReportYear     = dto.General.ReportYear;
        r.ReportWeek     = dto.General.ReportWeek;
        r.WeekStart      = dto.General.WeekStart;
        r.WeekEnd        = dto.General.WeekEnd;
        r.ClientName     = dto.General.ClientName;
        r.Summary        = dto.General.Summary;

        r.OverviewStatus = dto.Overview.Status;
        r.ApprovedBudget = dto.Overview.ApprovedBudget;
        r.CurrentBudget  = dto.Overview.CurrentBudget;
        r.OverrunHours   = dto.Overview.Overrun;
        r.ProgressPercent= dto.Overview.Progress;
        // TotalHours is recomputed in the service; do not copy from DTO.

        r.SprintStatus   = dto.Sprint.Status;
        r.SprintProgress = dto.Sprint.Progress;
        r.SprintCapacity = dto.Sprint.Capacity;
        r.SprintEstimate = dto.Sprint.Estimate;
        r.SprintActual   = dto.Sprint.Actual;
        r.SprintStart    = dto.Sprint.Start;
        r.SprintEnd      = dto.Sprint.End;

        r.Epics.Clear();
        r.Epics.AddRange(dto.Epics.Select((e, i) => new Epic
        {
            SortOrder = i, EpicId = e.Id, Title = e.Title, Status = e.Status,
            Effort = e.Effort, Actual = e.Actual, Remaining = e.Remaining
        }));

        r.Pbis.Clear();
        r.Pbis.AddRange(dto.Pbis.Select((p, i) => new Pbi
        {
            SortOrder = i, PbiId = p.Id, Name = p.Name, Status = p.Status,
            Est = p.Est, Actual = p.Actual, Remaining = p.Remaining
        }));

        r.TimesheetEntries.Clear();
        r.TimesheetEntries.AddRange(dto.SprintTimesheet.Select((t, i) => new TimesheetEntry
        {
            SortOrder = i, Task = t.Task, Resource = t.Resource,
            Hours = t.Hours, Description = t.Desc
        }));

        r.WeeklyGroups.Clear();
        r.WeeklyGroups.AddRange(dto.WeeklyPBI.Select((g, gi) => new WeeklyGroup
        {
            SortOrder = gi, Title = g.Title, IsOpen = g.Open,
            Total = g.Items.Sum(x => x.Hours),
            Items = g.Items.Select((i, ii) => new WeeklyItem
            {
                SortOrder = ii, Name = i.Name, Hours = i.Hours
            }).ToList(),
        }));
    }
}
