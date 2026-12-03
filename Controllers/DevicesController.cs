using AlarmApi.Common;
using AlarmApi.Dtos;
using AlarmApi.Entities;
using AlarmApi.Exceptions;
using AlarmApi.Services;
using Microsoft.AspNetCore.Mvc;

namespace AlarmApi.Controllers;

[ApiController]
[Route("api/devices")]
public class DevicesController : ControllerBase
{
    private readonly DeviceService _deviceService;

    public DevicesController(DeviceService deviceService)
    {
        _deviceService = deviceService;
    }

    // 1. GET: /api/devices?take=2
    // take <= 0 由 Service 抛 BadRequestException，交给全局中间件翻成 400，这里不再兜底
    [HttpGet]
    public IActionResult GetDevices(int? take)
    {
        var devices = _deviceService.GetDevices(take);
        return Ok(ApiResult<List<Device>>.Success(devices));
    }

    // 2. GET: /api/devices/1
    [HttpGet("{id}")]
    public IActionResult GetDeviceById(int id)
    {
        var device = _deviceService.GetDeviceById(id);
        if (device == null)
        {
            return NotFound(ApiResult<Device>.Fail($"找不到 ID 为 {id} 的设备", 404));
        }
        return Ok(ApiResult<Device>.Success(device));
    }

    // 3. POST: /api/devices
    // 业务异常（重复 IP、IP 格式非法）同样由中间件统一翻译
    [HttpPost]
    public IActionResult AddDevice(DeviceDto dto)
    {
        var result = _deviceService.AddDevice(dto);
        var response = ApiResult<Device>.Success(result);
        return CreatedAtAction(nameof(GetDeviceById), new { id = result.Id }, response);
    }
}
