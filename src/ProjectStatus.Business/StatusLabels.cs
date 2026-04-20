using ProjectStatus.Data.Entities;

namespace ProjectStatus.Business;

// Maps the internal enum to the human-readable labels used by the UI.
public static class StatusLabels
{
    public const string Draft               = "Draft";
    public const string PendingTeamMember   = "Pending Team Member Submission";
    public const string PendingPmReview     = "Pending Project Manager Review";
    public const string Approved            = "Approved";

    public static string ToLabel(ReportStatus s) => s switch
    {
        ReportStatus.Draft              => Draft,
        ReportStatus.PendingTeamMember  => PendingTeamMember,
        ReportStatus.PendingPmReview    => PendingPmReview,
        ReportStatus.Approved           => Approved,
        _ => throw new ArgumentOutOfRangeException(nameof(s))
    };

    public static bool TryParse(string label, out ReportStatus status)
    {
        switch (label)
        {
            case Draft:             status = ReportStatus.Draft;            return true;
            case PendingTeamMember: status = ReportStatus.PendingTeamMember;return true;
            case PendingPmReview:   status = ReportStatus.PendingPmReview;  return true;
            case Approved:          status = ReportStatus.Approved;         return true;
        }
        // Also accept enum member names for API-style callers (PATCH body).
        return Enum.TryParse(label, out status);
    }

    public static readonly IReadOnlyList<string> AllLabels = new[]
    {
        Draft, PendingTeamMember, PendingPmReview, Approved
    };
}
