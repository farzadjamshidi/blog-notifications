using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.JsonWebTokens;

namespace Blog.Notifications.Authorization;

// Same pattern as Blog.API (learning-notes 53, K2): pick the validating scheme by the token's issuer.
public static class AuthSchemes
{
    public const string Bearer = "Bearer";
    public const string Local = "Local";
    public const string Keycloak = "Keycloak";
    private const string HubPath = "/notification";

    public static string Select(HttpContext context, string keycloakIssuer)
    {
        var token = ReadToken(context.Request);
        if (string.IsNullOrEmpty(token)) return Local;

        try
        {
            // Not validated here — only decides who validates it.
            return new JsonWebToken(token).Issuer == keycloakIssuer ? Keycloak : Local;
        }
        catch (ArgumentException)
        {
            return Local;
        }
    }

    // Browsers can't set headers on a WebSocket handshake: a direct SignalR client sends ?access_token= on the hub path.
    public static Task ReadQueryToken(MessageReceivedContext context)
    {
        var queryToken = QueryToken(context.Request);
        if (!string.IsNullOrEmpty(queryToken)) context.Token = queryToken;
        return Task.CompletedTask;
    }

    private static string? ReadToken(HttpRequest request)
    {
        var header = request.Headers.Authorization.ToString();
        return header.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase) ? header["Bearer ".Length..].Trim() : QueryToken(request);
    }

    private static string? QueryToken(HttpRequest request)
        => request.Path.StartsWithSegments(HubPath) ? request.Query["access_token"].ToString() : null;
}

public class KeycloakSettings
{
    public string Authority { get; set; } = "";
    public string Audience { get; set; } = "";
    public string? MetadataAddress { get; set; }
    public bool RequireHttpsMetadata { get; set; } = true;
}
