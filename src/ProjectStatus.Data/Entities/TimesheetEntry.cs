namespace ProjectStatus.Data.Entities;

public class TimesheetEntry
{
    public int Id { get; set; }
    public int ReportId { get; set; }
    public int SortOrder { get; set; }
    public string Task { get; set; } = "";
    public string Resource { get; set; } = "";
    public double Hours { get; set; }
    public string Description { get; set; } = "";
}
