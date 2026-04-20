namespace ProjectStatus.Data.Entities;

public class Pbi
{
    public int Id { get; set; }
    public int ReportId { get; set; }
    public int SortOrder { get; set; }
    public string PbiId { get; set; } = "";
    public string Name { get; set; } = "";
    public string Status { get; set; } = "Not Started";
    public double Est { get; set; }
    public double Actual { get; set; }
    public double Remaining { get; set; }
}
