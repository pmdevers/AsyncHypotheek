namespace AsyncHypotheek.Klant.Domain.Abstractions;

public interface IIdentifiable<out TId>
    where TId : notnull
{
    TId Id { get; }
}
