using AsyncHypotheek.Security.Domain;
using AsyncHypotheek.Shared.Domain.ValueObjects;
using MinimalKafka.Stream.Aggregate;

namespace AsyncHypotheek.Security.Features.Users;

[AggregateProjector<UserKey, User>]
public partial class UserProjector
{
    public const string EventsTopic = "user-events";
    public const string StateTopic = "users";
    public const string ErrorTopic = "user-errors";

    public static ApplyResults<User> Apply(UserKey key, User? current, UserCreated @event)
    {
        if (current is null)
        {
            return new User()
            {
                UserId = key,
                SubjectId = @event.SubjectId,
                Name = @event.Name,
                PasswordHash = @event.PasswordHash
            };
        }
        else
        {
            return ApplyResults<User>.Fail("User already exists.");
        }
    }

    public static ApplyResults<User> Apply(User? current, UserNameChanged @event)
    {
        if (current is null)
        {
            return ApplyResults<User>.Fail("User does not exist.");
        }

        return current with
        {
            Name = @event.Name
        };
    }

    public static ApplyResults<User> Apply(User? current, UserPasswordChanged @event)
    {
        if (current is null)
        {
            return ApplyResults<User>.Fail("User does not exist.");
        }

        return current with
        {
            PasswordHash = @event.PasswordHash
        };
    }
}

public sealed record UserCreated(Guid SubjectId, string Name, string PasswordHash);
public sealed record UserNameChanged(string Name);
public sealed record UserPasswordChanged(string PasswordHash);
