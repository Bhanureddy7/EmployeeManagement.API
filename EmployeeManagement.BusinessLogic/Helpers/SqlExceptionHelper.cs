using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace EmployeeManagement.BusinessLogic.Helpers;

public static class SqlExceptionHelper
{
    private const int SqlUniqueIndexViolation = 2601;
    private const int SqlUniqueConstraintViolation = 2627;

    public static bool TryGetSqlUniqueViolation(
        DbUpdateException exception,
        out SqlException? sqlException)
    {
        var current = exception.InnerException;
        while (current is not null)
        {
            if (current is SqlException sqlEx &&
                (sqlEx.Number == SqlUniqueIndexViolation || sqlEx.Number == SqlUniqueConstraintViolation))
            {
                sqlException = sqlEx;
                return true;
            }

            current = current.InnerException;
        }

        sqlException = null;
        return false;
    }
}
