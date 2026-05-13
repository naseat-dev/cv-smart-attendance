namespace SmartAttendance.Application.Dtos.ResponseResult
{
    public class ListResult<T> : ResponseResult<T>
    {
        public new List<T>? Data { get; set; }
        public string? Message { get; set; }
        public new bool Succeeded { get; set; }
        public new int StatusCode { get; set; }

        public ListResult(bool succeeded, List<T>? data, string message = "", int statusCode = 200)
        {
            Data = data;
            Succeeded = succeeded;
            StatusCode = statusCode;
            Message = message;
        }

        public ListResult(bool succeeded, List<T>? data, int statusCode = 200)
        {
            Data = data;
            Succeeded = succeeded;
            StatusCode = statusCode;
        }

        public static Task<ListResult<T>> SuccessAsync(bool succeeded, List<T>? data, int statusCode = 200)
        {
            return Task.FromResult(new ListResult<T>(succeeded, data, statusCode));
        }

        public static Task<ListResult<T>> SuccessAsync(bool succeeded, List<T>? data, string message = "",
            int statusCode = 200)
        {
            return Task.FromResult(new ListResult<T>(succeeded, data, message, statusCode));
        }
    }
}