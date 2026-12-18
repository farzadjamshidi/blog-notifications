using Microsoft.AspNetCore.Authentication.JwtBearer;

namespace Blog.Notifications.Authorization;

public static class HubTokens
{
    private const string HubPath = "/notification";

    // Browsers can't set headers on a WebSocket handshake: a direct SignalR client sends ?access_token= on the hub path.
    public static Task ReadQueryToken(MessageReceivedContext context)
    {
        var token = context.Request.Query["access_token"].ToString();
        if (!string.IsNullOrEmpty(token) && context.Request.Path.StartsWithSegments(HubPath)) context.Token = token;
        return Task.CompletedTask;
    }
}

public class KeycloakSettings
{
    public string Authority { get; set; } = "";
    public string Audience { get; set; } = "";
    public string? MetadataAddress { get; set; }
    public bool RequireHttpsMetadata { get; set; } = true;
}
