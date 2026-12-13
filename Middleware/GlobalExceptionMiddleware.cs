using AlarmApi.Common;
using AlarmApi.Exceptions;

namespace AlarmApi.Middleware;

/// <summary>
/// 全局异常翻译：Service 只管抛，这里统一决定 HTTP 状态码与返回体。
/// 新增业务异常类型时，在这里加一个 if 分支即可，不用动 Controller。
/// </summary>
public class GlobalExceptionMiddleware
{
    // ==========================================
    // 📌 1. 人事：下一站 + 日志器
    // ==========================================
    private readonly RequestDelegate _next;//内置委托 
    //日志系统
    private readonly ILogger<GlobalExceptionMiddleware> _logger;

    public GlobalExceptionMiddleware(RequestDelegate next, ILogger<GlobalExceptionMiddleware> logger)
    {
        _next = next;
        _logger = logger;
    }

    // ==========================================
    // 📌 2. 管线入口：先钻进去，再在门口等它出来
    // ==========================================
    // try 里的 _next 就是放行；catch 是蹲在门口接漏网的异常
    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await _next(context);
        }
        catch (Exception ex)
        {
            // 响应(response)已经开始写出（例如下载中途失败），头信息已发出去，改不了状态码
            if (context.Response.HasStarted)
            {
                _logger.LogError(ex, "响应已开始后发生异常，无法返回统一错误体：{Path}", context.Request.Path);
                throw;
            }

            var (statusCode, message) = ex switch
            {
                NotFoundException not => (404, not.Message),
                DuplicateIpException dup => (409, dup.Message),
                DeviceHasAlarmsException dev => (409, dev.Message),
                BadRequestException bad => (400, bad.Message),
                _ => (500, "服务器内部错误，请联系管理员")
            };

            // 4xx 属于调用方的问题，记 Warning 就够；5xx 是自己的 bug，必须带堆栈
            if (statusCode >= 500)
            {
                //后端问题，提交post/get and path
                _logger.LogError(ex, "未处理异常：{Method} {Path}", context.Request.Method, context.Request.Path);
            }
            else
            {
                //警告 
                _logger.LogWarning("业务异常 {Type}：{Message}（{Method} {Path}）",
                    ex.GetType().Name, ex.Message, context.Request.Method, context.Request.Path);
            }
            context.Response.Clear();//防止“半截乱码 + 一段 JSON”
            context.Response.StatusCode = statusCode;//switch里的statusCode
            context.Response.ContentType = "application/json";

            await context.Response.WriteAsJsonAsync(ApiResult<object>.Fail(message, statusCode));//转化JSON 纯文本字符串，写入HTTP 响应
        }
    }
}
