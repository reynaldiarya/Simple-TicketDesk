namespace SimpleTicketDesk.Application.Security;

// Authorization policy names shared by controller attributes and Program.cs registration.
public static class AppPolicies
{
    // Category and user administration is restricted to the Admin role.
    public const string AdminOnly = "AdminOnly";

    // Staff-only screens (queue views, future assignment actions) allow both Agent and Admin.
    public const string StaffOnly = "StaffOnly";

    // Public registration creates Customers; only Customers can submit new helpdesk tickets.
    public const string CustomerOnly = "CustomerOnly";
}
