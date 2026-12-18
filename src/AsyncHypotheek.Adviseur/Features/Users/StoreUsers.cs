using AsyncHypotheek.Adviseur.Domain;
using AsyncHypotheek.Adviseur.Domain.Abstractions;
using MinimalKafka.Attributes;

namespace AsyncHypotheek.Adviseur.Features.Users;

public static class StoreUsers
{
    public const string Topic = "users";
    public static async Task HandleAsync([FromServices] IUnitOfWork unitOfWork, [FromValue] User user, CancellationToken cancellationToken)
    {
        var repository = unitOfWork.GetRepository<User, string>();

        repository.Add(user);

        await unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
