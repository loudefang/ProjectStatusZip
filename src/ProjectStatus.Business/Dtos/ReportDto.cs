namespace ProjectStatus.Business.Dtos;

public class ReportDto
{
    public string Code { get; set; } = "";
    public string Project { get; set; } = "";
    public string Name { get; set; } = "";
    public string Week { get; set; } = "";
    public string Manager { get; set; } = "";
    public string Status { get; set; } = "Draft";
    public string Created { get; set; } = "";

    public GeneralDto General { get; set; } = new();
    public OverviewDto Overview { get; set; } = new();
    public SprintDto Sprint { get; set; } = new();

    public List<EpicDto> Epics { get; set; } = new();
    public List<PbiDto> Pbis { get; set; } = new();
    public List<TimesheetEntryDto> SprintTimesheet { get; set; } = new();
    public List<WeeklyGroupDto> WeeklyPBI { get; set; } = new();
}

public class GeneralDto
{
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
}

public class OverviewDto
{
    public string Status { get; set; } = "Active";
    public double ApprovedBudget { get; set; }
    public double CurrentBudget { get; set; }
    public double TotalHours { get; set; }
    public double Overrun { get; set; }
    public int Progress { get; set; }
}

public class SprintDto
{
    public string Status { get; set; } = "Not Started";
    public string Progress { get; set; } = "";
    public double Capacity { get; set; }
    public double Estimate { get; set; }
    public double Actual { get; set; }
    public string Start { get; set; } = "";
    public string End { get; set; } = "";
}

public class EpicDto
{
    public string Id { get; set; } = "";
    public string Title { get; set; } = "";
    public string Status { get; set; } = "Not Started";
    public double Effort { get; set; }
    public double Actual { get; set; }
    public double Remaining { get; set; }
}

public class PbiDto
{
    public string Id { get; set; } = "";
    public string Name { get; set; } = "";
    public string Status { get; set; } = "Not Started";
    public double Est { get; set; }
    public double Actual { get; set; }
    public double Remaining { get; set; }
}

public class TimesheetEntryDto
{
    public string Task { get; set; } = "";
    public string Resource { get; set; } = "";
    public double Hours { get; set; }
    public string Desc { get; set; } = "";
}

public class WeeklyGroupDto
{
    public string Title { get; set; } = "";
    public bool Open { get; set; } = true;
    public double Total { get; set; }
    public List<WeeklyItemDto> Items { get; set; } = new();
}

public class WeeklyItemDto
{
    public string Name { get; set; } = "";
    public double Hours { get; set; }
}
