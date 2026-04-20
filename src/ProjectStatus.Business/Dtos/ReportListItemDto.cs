namespace ProjectStatus.Business.Dtos;

public class ReportListItemDto
{
    public string Code { get; set; } = "";
    public string Project { get; set; } = "";
    public string Name { get; set; } = "";
    public string Week { get; set; } = "";
    public string Manager { get; set; } = "";
    public string Status { get; set; } = "";       // human-readable label
    public string Created { get; set; } = "";      // display-formatted
}
