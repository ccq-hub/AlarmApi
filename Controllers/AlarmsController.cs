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
    private readonly AlarmsServices _services;
    public AlarmsController(AlarmsServices services)
    {
        _services = services;
    }

    [HttpGet]
    public IActionResult GetAlarms(int? deviceId, int? take, int? beforeId = null)
    {
        var alarms = _services.GetAlarms(deviceId, take, beforeId);
        return Ok(ApiResult<PagedResult<AlarmDto>>.Success(alarms));
    }

}