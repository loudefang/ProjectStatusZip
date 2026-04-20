using ProjectStatus.Business.Dtos;

namespace ProjectStatus.Business.Services;

public class OptionsService : IOptionsService
{
    // Mirrors the prototype's hard-coded dropdowns so UI parity is preserved.
    public OptionsDto GetOptions() => new()
    {
        Projects = new[]
        {
            "PMO - R&D Project Management Policy and Process Update",
            "Skill Inventory — Quarterly Refresh",
            "Network Change Plan - North Region",
            "Timesheet Review Workflow Enhancement",
            "Performance Evaluation App — S5",
            "Implementation Dashboard Rollout",
            "Change Request Workflow — Stage 2",
        },
        Weeks = new[]
        {
            "2026 W16 (04/12/2026 - 04/18/2026)",
            "2026 W15 (04/05/2026 - 04/11/2026)",
            "2026 W14 (03/29/2026 - 04/04/2026)",
            "2026 W13 (03/22/2026 - 03/28/2026)",
        },
        Managers = new[] { "Louis Lou", "Aaron Methratta", "Michelle Abernethy" },
        Reviewers = new[] { "Kenneth Price", "Marc Moran", "Michelle Abernethy" },
        Areas = new[] { "R&D", "PMO", "Operations", "Infrastructure" },
        Statuses = StatusLabels.AllLabels,
    };
}
