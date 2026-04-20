namespace ProjectStatus.Business.Dtos;

public class ReportQuery
{
    public string? Q { get; set; }
    public string? Area { get; set; }
    public string? Manager { get; set; }
    public string? Week { get; set; }
    public string? Status { get; set; }
    public string? Reviewer { get; set; }
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 50;
}
