namespace SimpleTicketDesk.Application.Security;

// Custom claim names so the Web layer can read profile data without querying Identity on every request.
public static class AppClaimTypes
{
    public const string FullName = "full_name";
}
