namespace ClinicManagement.Web.Models;

public class ApiResponse<T>
{
    public bool Success { get; set; }
    public string Message { get; set; } = string.Empty;
    public T? Data { get; set; }
    public string[] Errors { get; set; } = Array.Empty<string>();

    public static ApiResponse<T> CreateSuccess(T data, string message)
    {
        return new ApiResponse<T>
        {
            Success = true, Data = data, Message = message
        };
    }

    public static ApiResponse<T> CreateFailure(string message, params string[] errors)
    {
        return new ApiResponse<T>
        {
            Success = false, Message = message, Errors = errors
        };
    }
}
