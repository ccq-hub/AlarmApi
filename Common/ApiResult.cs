namespace AlarmApi.Common;

/// <summary>
/// 统一返回外壳：成功与失败共用一个结构，前端只写一次解析。
/// Code：失败时与 HTTP 状态码一致，成功固定为 0。
/// </summary>
public class ApiResult<T>
{
    // ==========================================
    // 📌 1. 外壳：code / message / data 三件套
    // ==========================================
    public int Code { get; set; }
    public string Message { get; set; } = string.Empty;
    public T? Data { get; set; }

    // ==========================================
    // 📌 2. 工厂方法：成功 code 固定 0，失败 code 与 HTTP 状态码同值
    // ==========================================
    public static ApiResult<T> Success(T data, string msg = "操作成功")
        => new ApiResult<T> { Code = 0, Message = msg, Data = data };

    public static ApiResult<T> Fail(string msg, int code = 400)
        => new ApiResult<T> { Code = code, Message = msg, Data = default };
}
