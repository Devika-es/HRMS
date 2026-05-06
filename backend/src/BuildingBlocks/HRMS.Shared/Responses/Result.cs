namespace HRMS.Shared.Responses;

public class Result<T>
{
    public bool Success { get; set; }
    public string Message { get; set; } = string.Empty;
    public T? Data { get; set; }
    public string[] Errors { get; set; } = Array.Empty<string>();
    public string Timestamp { get; set; } = DateTime.UtcNow.ToString("O");
    public string TraceId { get; set; } = Guid.NewGuid().ToString();

    public static Result<T> ReturnSuccess(T data, string message = "Success")
    {
        return new Result<T> { Success = true, Data = data, Message = message };
    }

    public static Result<T> ReturnFailure(string message, string[]? errors = null)
    {
        return new Result<T> { Success = false, Message = message, Errors = errors ?? Array.Empty<string>() };
    }
}
