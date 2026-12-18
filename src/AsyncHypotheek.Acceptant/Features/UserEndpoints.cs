using System.Text.Json;
using Microsoft.Extensions.Caching.Distributed;

namespace AsyncHypotheek.Acceptant.Features;

public sealed record User(string UserId, string Name, string PasswordHash);

public static class UserEndpoints
{
    public static void MapUserEndpoints(this WebApplication app)
    {
        var users = app.MapGroup("/api/users").WithTags("Users");
        users.MapGet("/{userId}", async (string userId, IDistributedCache cache, CancellationToken cancellationToken) =>
        {
            var value = await cache.GetStringAsync(Key(userId), cancellationToken);
            return value is null ? Results.NotFound() : Results.Ok(JsonSerializer.Deserialize<User>(value));
        });
        users.MapPost("/", async (User user, IDistributedCache cache, CancellationToken cancellationToken) =>
        {
            await cache.SetStringAsync(Key(user.UserId), JsonSerializer.Serialize(user), cancellationToken);
            return Results.Accepted($"/api/users/{Uri.EscapeDataString(user.UserId)}");
        });
    }

    private static string Key(string userId) => $"entity:{typeof(User).FullName}:{Uri.EscapeDataString(userId)}";
}
