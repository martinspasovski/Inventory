namespace Inventory.Application.Errors;

public abstract class UniqueFieldConflictException(string fieldName, string title, string message) : Exception(message)
{
    public string FieldName { get; } = fieldName;
    public string Title { get; } = title;
}
