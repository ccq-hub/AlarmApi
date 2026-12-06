using AlarmApi.Common;
using AlarmApi.Dtos;
using AlarmApi.Entities;
using AlarmApi.Exceptions;
using AlarmApi.Services;
using Microsoft.AspNetCore.Mvc;

namespace AlarmApi.Controllers;

[ApiController]
[Route("api/alarms")]
public class AlarmsController : ControllerBase
{
    // ==========================================
    // 📌 1. 人事：Service 由容器递过来，不自己 new
    // ==========================================
    private readonly AlarmsServices _services;
    public AlarmsController(AlarmsServices services)
    {
        _services = services;
    }

    // ==========================================
    // 📌 2. 接口：告警查询 GET /api/alarms
    // ==========================================
    // 这里只做三件事：接参数 → 调 Service → 套 ApiResult 外壳
    // 参数校验、查库、分页全在 AlarmsService，Controller 不重复兜底
    [HttpGet]
    public IActionResult GetAlarms(int? deviceId, int? take, int? beforeId = null)
    {
        var alarms = _services.GetAlarms(deviceId, take, beforeId);
        return Ok(ApiResult<PagedResult<AlarmDto>>.Success(alarms));
    }

}