namespace AsyncHypotheek.Klant.Features.Users;

public static class Feature
{
    extension(WebApplication app)
    {
        public static void MapUsers()
        {
            var group = app.MapGroup("/api/users")
                .WithTags("Users");


        }
    }
}
