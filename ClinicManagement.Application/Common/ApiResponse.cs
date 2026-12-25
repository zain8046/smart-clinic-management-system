namespace ClinicManagement.Application.Common;

public class ApiResponse<T>
{
    // Indicates whether the operation succeeded.
    public bool Success { get; set; }

    // Provides a readable result message.
    public string Message { get; set; } = string.Empty;

    // Contains the actual response data.
    public T? Data { get; set; }

    // Contains errors if the operation failed.
    public string[] Errors { get; set; } = Array.Empty<string>();

    // Creates a successful API response.
    public static ApiResponse<T> CreateSuccess(
        T data,
        string message = "Operation successful.")
    {
        return new ApiResponse<T>
        {
            Success = true,
            Message = message,
            Data = data
        };
    }

    // Creates a failed API response.
    public static ApiResponse<T> CreateFailure(
        string message,
        string[]? errors = null)
    {
        return new ApiResponse<T>
        {
            Success = false,
            Message = message,
            Data = default,
            Errors = errors ?? Array.Empty<string>()
        };
    }
}