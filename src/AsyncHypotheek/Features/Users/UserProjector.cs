using AsyncHypotheek.Domain.Entities;
using MinimalKafka.Stream.Aggregate;

namespace AsyncHypotheek.Features.Users;

[AggregateProjector<User>]
public partial class UserProjector
{
    public static ApplyResults<User> Apply(User? current, CreateUser.CreateUserCommand command)
    {
        if (current is not null)
        {
            return ApplyResults<User>.Fail("User with id Already exists");
        }

        return new User
        {
            Id = command.UserId,
            Name = command.Username,
            PasswordHash = command.Password
        };
    }
}
