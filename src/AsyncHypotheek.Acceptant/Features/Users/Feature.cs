namespace AsyncHypotheek.Acceptant.Features.Users;

public static class Feature
{
    extension(WebApplication app)
    {
        public WebApplication MapUsers()
        {
            var group = app.MapGroup("/acceptant/api/users").WithTags("Users");
            group.MapPost(CreateUser.Route, CreateUser.HandleAsync);
            group.MapGet(GetUser.Route, GetUser.HandleAsync);
            return app;
        }
    }
}
