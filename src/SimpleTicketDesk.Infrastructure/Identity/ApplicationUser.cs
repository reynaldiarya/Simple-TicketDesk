using Microsoft.AspNetCore.Identity;

namespace SimpleTicketDesk.Infrastructure.Identity;

// Identity user lives in Infrastructure so Domain stays free of ASP.NET Core Identity references; same id is stored on tickets as plain strings.
public class ApplicationUser : IdentityUser
{
    public string FullName { get; set; } = string.Empty;

    // Optional team membership; agents with a team see only their team's unassigned queue plus their own assignments.
    public int? TeamId { get; set; }
}
