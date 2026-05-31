namespace ECommerce.Shared.Domain;

public abstract class Entity<TId>
    where TId : notnull
{
    protected Entity()
    {
    }

    protected Entity(TId id)
    {
        Id = id;
    }

    public TId Id { get; private set; } = default!;

    public override bool Equals(object? obj)
    {
        return obj is Entity<TId> entity &&
               GetType() == entity.GetType() &&
               EqualityComparer<TId>.Default.Equals(Id, entity.Id);
    }

    public override int GetHashCode()
    {
        return HashCode.Combine(GetType(), Id);
    }
}
