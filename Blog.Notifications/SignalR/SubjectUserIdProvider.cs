using Microsoft.AspNetCore.SignalR;

namespace Blog.Notifications.SignalR;

// SignalR's default reads ClaimTypes.NameIdentifier; Keycloak tokens identify the user by sub (K7: the only token kind).
public class SubjectUserIdProvider : IUserIdProvider
{
    public string? GetUserId(HubConnectionContext connection) => connection.User?.FindFirst("sub")?.Value;
}
