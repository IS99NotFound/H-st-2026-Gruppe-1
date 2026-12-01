namespace H_st_2026_Gruppe_1.Models;

    // Allowed values for the Status-columns. Remember to match these with ENUM values in database/schema.sql.
public static class IncidentStatus
{
    public const string Active = "active";
    public const string Resolved = "resolved";
}

public static class NeedStatus
{
    public const string New = "new";
    public const string UnderReview = "under_review";
    public const string Assigned = "assigned";
    public const string Resolved = "resolved";
    public const string Cancelled = "cancelled";
    public const string Rejected = "rejected";

    public static readonly string[] Open = { New, UnderReview, Assigned };
    public static readonly string[] Closed = { Resolved, Cancelled };

    // IsClosed is only for objects loaded into memory, for queries, use Closed.Contains(...). Otherwise program will crash
    public static bool IsClosed(string status) => Closed.Contains(status);
}

public static class ResourceStatus
{
    public const string Available = "available";
    public const string Unavailable = "unavailable";
    public const string Withdrawn = "withdrawn";
}

public static class MatchStatus
{
    public const string Proposed = "proposed";
    public const string Accepted = "accepted";
    public const string Declined = "declined";
    public const string Completed = "completed";
}