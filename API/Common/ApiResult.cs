namespace BlogApi.Common;

/// <summary>统一返回结构</summary>
public class ApiResult
{
    public int Code { get; set; }
    public string Message { get; set; } = "ok";
    public object? Data { get; set; }

    public static ApiResult Ok(object? data = null, string message = "ok")
        => new() { Code = 0, Message = message, Data = data };

    public static ApiResult Fail(string message, int code = 1)
        => new() { Code = code, Message = message };
}

/// <summary>分页结果</summary>
public class PagedResult<T>
{
    public int Total { get; set; }
    public List<T> Items { get; set; } = new();
}
