namespace ProjectStatus.Business.Dtos;

public class CreateReportDto
{
    public string Project { get; set; } = "";
    public string Name { get; set; } = "";
    public string Week { get; set; } = "";
    public string? Template { get; set; }   // accepted but ignored for now
}
