namespace Inventory.Domain;

public interface IAuditedEntity
{
    DateTimeOffset CreatedOn { get; }
    DateTimeOffset ModifiedOn { get; }
}
