namespace AsyncHypotheek.Acceptant.Domain.Abstractions;

public interface IIdentifiable<out TId>
    where TId : notnull
{
    TId Id { get; }
}
