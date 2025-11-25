namespace Proyecto2.Api.Controllers;

public class ApiResponse
{
    public bool Success { get; set; }
    public string? Message { get; set; }
    public bool LockedOut { get; set; }
}

public class ApiResponse<T> : ApiResponse
{
    public T? Data { get; set; }
}
