using AlarmApi.Services;
using Microsoft.AspNetCore.Mvc;
namespace AlarmApi.Controllers;

//controller配置和映射
[ApiController]
[Route("api/[controller]")]
public class DevicesController : ControllerBase
{
    private readonly DeviceService _service;

    // 构造函数注入大厨
    public DevicesController(DeviceService service)
    {
        _service = service;
    }

    // 1. GET: /api/devices?take=2
    [HttpGet]
    public IActionResult GetDevices(int? take)
    {
        try
        {
            var devices = _service.GetDevices(take);
            return Ok(devices); //  Results.Ok()
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { error = ex.Message }); //  Results.BadRequest()
        }
    }
    // 2. GET: /api/devices/1
    [HttpGet("{id}")] // 注意这里的花括号，代表它是个路由参数
    public IActionResult GetDeviceById(int id)
    {
        var device = _service.GetDeviceById(id);
        if (device == null)
        {
            return NotFound(new { error = $"找不到 ID 为 {id} 的设备" }); // Results.NotFound()
        }
        return Ok(device);
    }
    // 3. POST: /api/devices
    [HttpPost]
    public IActionResult AddDevice(DeviceDto dto)
    {
        try
        {
            var result = _service.AddDevice(dto);
            //  Results.Created()，这里用 CreatedAtAction 更高级
            return CreatedAtAction(nameof(GetDeviceById), new { id = result.Id }, result);
        }
        catch (DuplicateIpException ex)
        {
            return Conflict(new { error = ex.Message }); // Results.Conflict()，返回 409
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { error = ex.Message }); // 返回 400
        }
    }
}
