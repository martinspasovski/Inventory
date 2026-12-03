using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace Inventory.Infrastructure.Persistence;

internal static class SqlUniqueViolation
{
    private const int DuplicateUniqueIndexKey = 2601;
    private const int UniqueConstraintViolation = 2627;

    public static bool Matches(DbUpdateException exception, string indexName)
    {
        return exception.InnerException is SqlException sqlException &&
            sqlException.Errors.Cast<SqlError>().Any(error =>
                error.Number is DuplicateUniqueIndexKey or UniqueConstraintViolation &&
                error.Message.Contains($"'{indexName}'", StringComparison.Ordinal));
    }
}
