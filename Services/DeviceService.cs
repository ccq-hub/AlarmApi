using AlarmApi.Dtos;
using AlarmApi.Entities;
using AlarmApi.Exceptions;
using Microsoft.AspNetCore.Authorization.Infrastructure;

namespace AlarmApi.Services;

public class DeviceService
{
    // ==========================================
    // 📌 1. 人事：数据库上下文由容器递进来
    // ==========================================
    private readonly AlarmDbContext _db;
    public DeviceService(AlarmDbContext db)
    {
        _db = db;
    }
    // ==========================================
    // 📌 2. 新增：两道查重，先接口层后数据库层
    // ==========================================
    //post http
    public DeviceDto AddDevice(DeviceCreateDto dto)
    {
        // 普通409
        if (_db.Devices.Any(d => d.IpAddress == dto.IpAddress))
        {
            throw new DuplicateIpException(dto.IpAddress, "接口层拦截");
        }
        // 2. 存库
        try
        {
            var validDevice = new Device(0, dto.Name, dto.IpAddress);
            _db.Devices.Add(validDevice);
            _db.SaveChanges();
            var query = new DeviceDto { Id = validDevice.Id, Name = validDevice.Name, IpAddress = validDevice.IpAddress };
            return query;
        }
        //同时请求时SQLite 的唯一约束冲突（错误码19）
        catch (Microsoft.EntityFrameworkCore.DbUpdateException ex)
       when (ex.InnerException is Microsoft.Data.Sqlite.SqliteException { SqliteErrorCode: 19 })
        {
            // 同时请求409
            throw new DuplicateIpException(dto.IpAddress, "数据库唯一索引拦截");
        }
    }
    // ==========================================
    // 📌 3. 列表：校验 → 排序 → 截断
    // ==========================================
    //get take name
    public List<DeviceDto> GetDevices(int? take, string? name)
    {
        var query = _db.Devices
        .OrderBy(d => d.Id)
        .AsQueryable();

        if (!string.IsNullOrWhiteSpace(name))
            if (name.Length > 50)
            {
                throw new BadRequestException($"输入格式不合法：最多 50 字，实际{name.Length}字");
            }
            else
            {
                query = query.Where(d => d.Name.Contains(name));
            }

        // 📌 业务防线：拦截小于等于 0 的参数，防止变成 500 错误，直接返回 400
        if (take.HasValue && take.Value <= 0)
            throw new BadRequestException("take 参数不能小于等于 0");
        // 📌 核心知识点：AsQueryable 只是拼 SQL 条件，此时并未去查库
        // 先排序再截断：不写 OrderBy 的话，Take 拿到哪几条由执行计划决定，分页会重复或漏数据

        if (take.HasValue)
            query = query.Take(take.Value);
        // 📌 扣动扳机：ToList() 才会真正生成 SQL 并发给数据库执行
        return query.Select(a => new DeviceDto
        {
            Id = a.Id,
            Name = a.Name,
            IpAddress = a.IpAddress
        }).ToList();
    }
    // ==========================================
    // 📌 4. 详情：查不到返回 null，由 Controller 决定 404
    // ==========================================
    //get id，允许null
    public DeviceDto? GetDeviceById(int id)
    {
        //null就不KeyNotFoundException,浪费性能,null是正常的业务结果
        var query = _db.Devices.Where(a => a.Id == id);
        return query.Select(a => new DeviceDto
        {
            Id = a.Id,
            Name = a.Name,
            IpAddress = a.IpAddress
        }).FirstOrDefault();
    }

    public bool DeleteDevice(int id)
    {
        try
        {
            var device = _db.Devices.Find(id);
            if (device == null)
                return false;

            if (!_db.Alarms.Any(a => a.DeviceId == id))
                _db.Devices.Remove(device);
            else
                throw new DeviceHasAlarmsException("（检查拦截）该设备还有告警未处理");

            _db.SaveChanges();
            return true;
        }
        catch (Microsoft.EntityFrameworkCore.DbUpdateException ex)
      when (ex.InnerException is Microsoft.Data.Sqlite.SqliteException { SqliteErrorCode: 19 })
        {
            // 同时请求409
            throw new DeviceHasAlarmsException("（数据库拦截）该设备还有告警未处理");
        }
    }
    public DeviceDto UpdateDevice(int id, DeviceUpdateDto dto)
    {
        var device = _db.Devices.Find(id);
        if (device == null)
            throw new NotFoundException($"没有id为{id}的设备");
        if (_db.Devices.Any(d => d.IpAddress == dto.IpAddress && d.Id != id))
            throw new DuplicateIpException(dto.IpAddress, "检查拦截");

        device.Update(dto.Name, dto.IpAddress);

        try
        {
            _db.SaveChanges();
        }
        catch (Microsoft.EntityFrameworkCore.DbUpdateException ex)
              when (ex.InnerException is Microsoft.Data.Sqlite.SqliteException { SqliteExtendedErrorCode: 2067 })
        {
            // 同时请求409
            throw new DuplicateIpException(dto.IpAddress, "数据库唯一索引拦截");
        }

        return new DeviceDto
        {
            Id = device.Id,
            Name = device.Name,
            IpAddress = device.IpAddress
        };
    }
}