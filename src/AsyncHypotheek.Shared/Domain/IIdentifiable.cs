namespace AsyncHypotheek.Domain.Abstractions;

public interface IIdentifiable<out TId>
    where TId : notnull
{
    TId Id { get; }
}
