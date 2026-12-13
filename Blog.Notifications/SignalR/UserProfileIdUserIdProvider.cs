using Microsoft.AspNetCore.SignalR;

namespace Blog.Notifications.SignalR;

// SignalR's default IUserIdProvider reads ClaimTypes.NameIdentifier, but
// this app's JWTs carry a custom "UserProfileId" claim instead — without
// this, Clients.User(...) would never match any connection.
// Keycloak tokens have no UserProfileId (this service has no DB), so they use sub (K5).
public class UserProfileIdUserIdProvider : IUserIdProvider
{
    public string? GetUserId(HubConnectionContext connection)
        => connection.User?.FindFirst("UserProfileId")?.Value
           ?? connection.User?.FindFirst("sub")?.Value;
}
