namespace SmartAttendance.Application.Dtos.ResponseResult
{
    public class PaginatedResult<T> : ResponseResult<T>
    {
        public PaginatedResult()
        {
        }

        public PaginatedResult(List<T>? data)
        {
            Data = data;
        }

        public PaginatedResult(bool succeeded, List<T>? data = default, string messages = "", int count = 0,
            int pageNumber = 1, int pageSize = 10, int statusCode = 200)
        {
            Data = data;
            StatusCode = statusCode;
            CurrentPage = pageNumber;
            Succeeded = succeeded;
            Messages = messages;
            PageSize = pageSize;
            TotalPages = (int)Math.Ceiling(count / (double)pageSize);
            TotalCount = count;
        }

        public new List<T>? Data { get; set; }
        public int CurrentPage { get; set; }
        public int TotalPages { get; set; }
        public int TotalCount { get; set; }
        public int PageSize { get; set; }

        public static PaginatedResult<T> ToPaginateResult(List<T>? data, int count, int pageNumber, int pageSize)
        {
            return new PaginatedResult<T>(true, data, "", count, pageNumber, pageSize);
        }

        public static PaginatedResult<T> ToPaginateResult(List<T>? data)
        {
            return new PaginatedResult<T>(true, data);
        }
    }
}