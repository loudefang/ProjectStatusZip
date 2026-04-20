namespace ProjectStatus.Data.Entities;

public class WeeklyGroup
{
    public int Id { get; set; }
    public int ReportId { get; set; }
    public int SortOrder { get; set; }
    public string Title { get; set; } = "";
    public bool IsOpen { get; set; } = true;
    public double Total { get; set; }
    public List<WeeklyItem> Items { get; set; } = new();
}
