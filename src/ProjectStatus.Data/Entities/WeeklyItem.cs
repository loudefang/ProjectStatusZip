namespace ProjectStatus.Data.Entities;

public class WeeklyItem
{
    public int Id { get; set; }
    public int GroupId { get; set; }
    public int SortOrder { get; set; }
    public string Name { get; set; } = "";
    public double Hours { get; set; }
}
