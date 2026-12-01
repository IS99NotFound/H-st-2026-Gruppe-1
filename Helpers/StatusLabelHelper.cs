namespace H_st_2026_Gruppe_1.Helpers;

using H_st_2026_Gruppe_1.Models;

// Translates the status values in the database to Norwegian text.
public static class StatusLabelHelper
{
    public static string DisplayName(string? status) => status switch
    {
        IncidentStatus.Active => "Aktiv",
        NeedStatus.New => "Ny",
        NeedStatus.UnderReview or MatchStatus.Proposed => "Vurderes",
        NeedStatus.Assigned or MatchStatus.Accepted => "Tildelt",
        NeedStatus.Resolved => "Løst",
        NeedStatus.Cancelled => "Kansellert",
        NeedStatus.Rejected or MatchStatus.Declined => "Avslått",
        MatchStatus.Completed => "Fullført",
        ResourceStatus.Available => "Tilgjengelig",
        ResourceStatus.Unavailable => "Utilgjengelig",
        ResourceStatus.Withdrawn => "Trukket tilbake",
        _ => status ?? ""
    };
}
