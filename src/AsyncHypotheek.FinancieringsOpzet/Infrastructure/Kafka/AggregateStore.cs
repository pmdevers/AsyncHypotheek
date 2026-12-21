using AsyncHypotheek.FinancieringsOpzet.Infrastructure.Storage;
using MinimalKafka.Stream.Aggregate;

namespace AsyncHypotheek.FinancieringsOpzet.Infrastructure.Kafka;

public class AggregateStore<TKey, TValue>(AppDbContext context) : IAggregateStore<TKey, TValue>
    where TKey : notnull
    where TValue : class
{
    public async Task<Aggregate<TValue>?> GetAsync(TKey key, CancellationToken cancellationToken)
    {
        var state = await context.Set<TValue>().FindAsync([key], cancellationToken);
        if (state is null)
            return null;

        var offset = context.Entry(state).Property<long?>(AppDbContext.KafkaOffsetProperty).CurrentValue
            ?? throw new InvalidOperationException($"No Kafka offset is stored for {typeof(TValue).Name} with key {key}.");
        return new Aggregate<TValue>(state, offset);
    }

    public async Task SaveAsync(TKey key, TValue state, long offset, CancellationToken cancellationToken)
    {
        var entry = context.Entry(state);
        var primaryKey = entry.Metadata.FindPrimaryKey();
        if (primaryKey is null || primaryKey.Properties.Count != 1 ||
            !Equals(entry.Property(primaryKey.Properties[0].Name).CurrentValue, key))
            throw new InvalidOperationException($"The {typeof(TValue).Name} state must have the supplied key.");

        var current = await context.Set<TValue>().FindAsync([key], cancellationToken);
        if (current is null)
        {
            context.Add(state);
            current = state;
        }
        else if (!ReferenceEquals(current, state))
        {
            context.Entry(current).CurrentValues.SetValues(state);
        }

        var offsetProperty = context.Entry(current).Property<long?>(AppDbContext.KafkaOffsetProperty);
        if (offsetProperty.CurrentValue is long previousOffset && offset <= previousOffset)
            throw new InvalidOperationException($"Kafka-offset {offset} is not newer than {previousOffset} for {typeof(TValue).Name} with key {key}.");

        offsetProperty.CurrentValue = offset;
        await context.SaveChangesAsync(cancellationToken);
    }
}
