namespace SimpleTicketDesk.Application.Security;

// Role names live in Application so services, policies, and views share one source of truth instead of string literals.
public static class AppRoles
{
    public const string Customer = "Customer";

    public const string Agent = "Agent";

    public const string Admin = "Admin";

    public static IReadOnlyList<string> All { get; } = new[] { Customer, Agent, Admin };
}
