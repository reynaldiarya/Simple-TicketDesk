namespace SimpleTicketDesk.Application.Security;

// Custom claim names so the Web layer can read profile data without querying Identity on every request.
public static class AppClaimTypes
{
    public const string FullName = "full_name";

    // Team membership is copied into the auth cookie like role claims so queue filtering needs no per-request user lookup.
    public const string TeamId = "team_id";
}
