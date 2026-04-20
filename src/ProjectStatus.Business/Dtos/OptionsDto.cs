namespace ProjectStatus.Business.Dtos;

public class OptionsDto
{
    public IReadOnlyList<string> Projects { get; init; } = Array.Empty<string>();
    public IReadOnlyList<string> Weeks { get; init; } = Array.Empty<string>();
    public IReadOnlyList<string> Managers { get; init; } = Array.Empty<string>();
    public IReadOnlyList<string> Reviewers { get; init; } = Array.Empty<string>();
    public IReadOnlyList<string> Areas { get; init; } = Array.Empty<string>();
    public IReadOnlyList<string> Statuses { get; init; } = Array.Empty<string>();
}
