namespace Brandintelle.Shared.Response;

public class CommonResponse<T>
{
    public bool Success { get; set; }
    public string Message { get; set; } = string.Empty;
    public T? Data { get; set; }
    public List<string> Errors { get; set; } = new();
    public int StatusCode { get; set; } = 200;

    public static CommonResponse<T> SuccessResult(T data, string message = "Success")
    {
        return new CommonResponse<T>
        {
            Success = true,
            Message = message,
            Data = data,
            StatusCode = 200
        };
    }

    public static CommonResponse<T> ErrorResult(string message, int statusCode = 400)
    {
        return new CommonResponse<T>
        {
            Success = false,
            Message = message,
            StatusCode = statusCode
        };
    }

    public static CommonResponse<T> ErrorResult(List<string> errors, string message = "Validation failed", int statusCode = 400)
    {
        return new CommonResponse<T>
        {
            Success = false,
            Message = message,
            Errors = errors,
            StatusCode = statusCode
        };
    }
}
