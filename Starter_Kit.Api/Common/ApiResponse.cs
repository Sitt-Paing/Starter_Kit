namespace Starter_Kit.Api.Common;

public class ApiResponse
{
    public bool Success { get; set; }
    public int Code { get; set; }
    public object? Data { get; set; }
    public string Message { get; set; } = string.Empty;
}
