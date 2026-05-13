using Microsoft.EntityFrameworkCore;

namespace SmartAttendance.Application.Dtos.ResponseResult
{
    public static class PaginationHelper
    {
        public static async Task<PaginatedResult<T>> ToPaginatedListAsync<T>(this IQueryable<T> source, int pageNumber,
            int pageSize, CancellationToken cancellationToken) where T : class
        {
            pageNumber = pageNumber == 0 ? 1 : pageNumber;
            pageSize = pageSize == 0 ? 10 : pageSize;
            var count = await source.CountAsync(cancellationToken: cancellationToken);
            pageNumber = pageNumber <= 0 ? 1 : pageNumber;
            var items = await source.Skip((pageNumber - 1) * pageSize).Take(pageSize).ToListAsync(cancellationToken);
            return PaginatedResult<T>.ToPaginateResult(items, count, pageNumber, pageSize);
        }
    }
}