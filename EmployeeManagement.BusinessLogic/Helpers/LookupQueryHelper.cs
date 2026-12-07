using EmployeeManagement.BusinessLogic.Exceptions;
using EmployeeManagement.Models.DTOs.Common;

namespace EmployeeManagement.BusinessLogic.Helpers;

public static class LookupQueryHelper
{
    public static TQuery ValidateAndNormalize<TQuery>(TQuery? queryParameters)
        where TQuery : LookupQueryParametersBase, new()
    {
        queryParameters ??= new TQuery();

        if (queryParameters.PageNumber < 1)
        {
            throw new BadRequestException("PageNumber must be greater than or equal to 1.");
        }

        if (queryParameters.PageSize < 1 || queryParameters.PageSize > LookupQueryParametersBase.MaxPageSize)
        {
            throw new BadRequestException(
                $"PageSize must be between 1 and {LookupQueryParametersBase.MaxPageSize}.");
        }

        return new TQuery
        {
            Search = string.IsNullOrWhiteSpace(queryParameters.Search)
                ? null
                : queryParameters.Search.Trim(),
            IsActive = queryParameters.IsActive,
            PageNumber = queryParameters.PageNumber,
            PageSize = queryParameters.PageSize
        };
    }
}
