using AlarmApi.Common;
using AlarmApi.Dtos;
using AlarmApi.Entities;
using AlarmApi.Services;
using Microsoft.AspNetCore.Mvc;

namespace AlarmApi.Controllers;

[ApiController]
[Route("api/devices")]
public class DevicesController : ControllerBase
{
    // ==========================================
    // 📌 1. 人事：Service 由容器递过来
    // ==========================================
    private readonly DeviceService _deviceService;

    public DevicesController(DeviceService deviceService)
    {
        _deviceService = deviceService;
    }

    // 1. GET: /api/devices?take=2&name=摄像
    // take <= 0、name 超过 50 字，都由 Service 抛 BadRequestException，交给全局中间件翻成 400，这里不再兜底
    // ==========================================
    // 📌 2. 接口1：设备列表 GET /api/devices?take=5&name=摄像
    // ==========================================
    [HttpGet]
    public IActionResult GetDevices(int? take, string? name)
    {
        var devices = _deviceService.GetDevices(take, name);
        return Ok(ApiResult<List<DeviceDto>>.Success(devices));
    }

    // 2. GET: /api/devices/1
    // ==========================================
    // 📌 3. 接口2：按 ID 查一台 GET /api/devices/1
    // ==========================================
    [HttpGet("{id}")]
    public IActionResult GetDeviceById(int id)
    {
        var device = _deviceService.GetDeviceById(id);
        if (device == null)
        {
            return NotFound(ApiResult<DeviceDto>.Fail($"找不到 ID 为 {id} 的设备", 404));
        }
        return Ok(ApiResult<DeviceDto>.Success(device));
    }

    // 3. POST: /api/devices
    // 业务异常（重复 IP、IP 格式非法）同样由中间件统一翻译
    // ==========================================
    // 📌 4. 接口3：新增设备 POST /api/devices
    // ==========================================
    // 成功返回 201，Location 由路由系统生成，不手抄 URL
    [HttpPost]
    public IActionResult AddDevice(DeviceCreateDto dto)
    {
        var result = _deviceService.AddDevice(dto);
        var response = ApiResult<DeviceDto>.Success(result);
        return CreatedAtAction(nameof(GetDeviceById), new { id = result.Id }, response);
    }

    [HttpDelete("{id}")]
    public IActionResult DeleteDevice(int id)
    {
        bool device = _deviceService.DeleteDevice(id);
        if (device)
            return NoContent();

        return NotFound(ApiResult<DeviceDto>.Fail($"找不到 ID 为 {id} 的设备", 404));
    }
    [HttpPut("{id}")]
    public IActionResult UpdateDevice(int id, DeviceUpdateDto dto)
    {
        var newdevice = _deviceService.UpdateDevice(id, dto);
        return Ok(ApiResult<DeviceDto>.Success(newdevice));
    }
}
