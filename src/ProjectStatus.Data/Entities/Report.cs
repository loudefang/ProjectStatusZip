namespace ProjectStatus.Data.Entities;

public class Report
{
    public int Id { get; set; }
    public string Code { get; set; } = "";

    // List-view metadata
    public string Project { get; set; } = "";
    public string Name { get; set; } = "";
    public string Week { get; set; } = "";
    public string Manager { get; set; } = "";
    public ReportStatus Status { get; set; } = ReportStatus.Draft;
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }

    // General section
    public string ProjectName { get; set; } = "";
    public string ProjectManager { get; set; } = "";
    public string ProjectStart { get; set; } = "";
    public string ProjectEnd { get; set; } = "";
    public string ReportYear { get; set; } = "";
    public string ReportWeek { get; set; } = "";
    public string WeekStart { get; set; } = "";
    public string WeekEnd { get; set; } = "";
    public string ClientName { get; set; } = "";
    public string Summary { get; set; } = "";

    // Overview section
    public string OverviewStatus { get; set; } = "Active";
    public double ApprovedBudget { get; set; }
    public double CurrentBudget { get; set; }
    public double TotalHours { get; set; }
    public double OverrunHours { get; set; }
    public int ProgressPercent { get; set; }

    // Sprint section
    public string SprintStatus { get; set; } = "Not Started";
    public string SprintProgress { get; set; } = "";
    public double SprintCapacity { get; set; }
    public double SprintEstimate { get; set; }
    public double SprintActual { get; set; }
    public string SprintStart { get; set; } = "";
    public string SprintEnd { get; set; } = "";

    // Children
    public List<Epic> Epics { get; set; } = new();
    public List<Pbi> Pbis { get; set; } = new();
    public List<TimesheetEntry> TimesheetEntries { get; set; } = new();
    public List<WeeklyGroup> WeeklyGroups { get; set; } = new();
}
