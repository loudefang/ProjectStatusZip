namespace ProjectStatus.Data.Entities;

public class Epic
{
    public int Id { get; set; }
    public int ReportId { get; set; }
    public int SortOrder { get; set; }
    public string EpicId { get; set; } = "";
    public string Title { get; set; } = "";
    public string Status { get; set; } = "Not Started";
    public double Effort { get; set; }
    public double Actual { get; set; }
    public double Remaining { get; set; }
}
