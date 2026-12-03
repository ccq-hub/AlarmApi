using AlarmApi.Common;
using AlarmApi.Exceptions;

namespace AlarmApi.Middleware;

/// <summary>
/// 全局异常翻译：Service 只管抛，这里统一决定 HTTP 状态码与返回体。
/// 新增业务异常类型时，在这里加一个 if 分支即可，不用动 Controller。
/// </summary>
public class GlobalExceptionMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<GlobalExceptionMiddleware> _logger;

    public GlobalExceptionMiddleware(RequestDelegate next, ILogger<GlobalExceptionMiddleware> logger)
    {
        _next = next;
        _logger = logger;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await _next(context);
        }
        catch (Exception ex)
        {
            // 响应已经开始写出（例如下载中途失败），头信息已发出去，改不了状态码
            if (context.Response.HasStarted)
            {
                _logger.LogError(ex, "响应已开始后发生异常，无法返回统一错误体：{Path}", context.Request.Path);
                throw;
            }

            var (statusCode, message) = ex switch
            {
                DuplicateIpException dup => (409, dup.Message),
                ArgumentException arg => (400, arg.Message),
                _ => (500, "服务器内部错误，请联系管理员")
            };

            // 4xx 属于调用方的问题，记 Warning 就够；5xx 是自己的 bug，必须带堆栈
            if (statusCode >= 500)
            {
                _logger.LogError(ex, "未处理异常：{Method} {Path}", context.Request.Method, context.Request.Path);
            }
            else
            {
                _logger.LogWarning("业务异常 {Type}：{Message}（{Method} {Path}）",
                    ex.GetType().Name, ex.Message, context.Request.Method, context.Request.Path);
            }

            context.Response.Clear();
            context.Response.StatusCode = statusCode;
            context.Response.ContentType = "application/json";

            await context.Response.WriteAsJsonAsync(ApiResult<object>.Fail(message, statusCode));
        }
    }
}
