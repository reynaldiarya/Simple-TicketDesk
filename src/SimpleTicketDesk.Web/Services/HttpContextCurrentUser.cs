using System.Globalization;
using System.Security.Claims;
using Microsoft.AspNetCore.Http;
using SimpleTicketDesk.Application.Common;
using SimpleTicketDesk.Application.Security;

namespace SimpleTicketDesk.Web.Services;

// Reads the signed-in user from the current HTTP request (Laravel's Auth facade equivalent) so Application services stay HttpContext-free.
public sealed class HttpContextCurrentUser : ICurrentUser
{
    private readonly IHttpContextAccessor _httpContextAccessor;

    public HttpContextCurrentUser(IHttpContextAccessor httpContextAccessor)
    {
        _httpContextAccessor = httpContextAccessor;
    }

    private ClaimsPrincipal? Principal => _httpContextAccessor.HttpContext?.User;

    public bool IsAuthenticated => Principal?.Identity?.IsAuthenticated == true;

    public string? UserId => IsAuthenticated ? Principal?.FindFirstValue(ClaimTypes.NameIdentifier) : null;

    public string? FullName => IsAuthenticated ? Principal?.FindFirstValue(AppClaimTypes.FullName) : null;

    public string? Email =>
        IsAuthenticated ? Principal?.FindFirstValue(ClaimTypes.Email) ?? Principal?.Identity?.Name : null;

    public int? TeamId
    {
        get
        {
            if (!IsAuthenticated)
            {
                return null;
            }

            var value = Principal?.FindFirstValue(AppClaimTypes.TeamId);
            return int.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out var teamId)
                ? teamId
                : null;
        }
    }

    public bool IsInRole(string role)
    {
        return IsAuthenticated && Principal!.IsInRole(role);
    }
}