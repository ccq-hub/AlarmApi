using AlarmApi.Dtos;
using AlarmApi.Entities;
using AlarmApi.Exceptions;
namespace AlarmApi.Services;

public class DeviceService
{
    private readonly AlarmDbContext _db;
    public DeviceService(AlarmDbContext db)
    {
        _db = db;
    }
    //post http
    public Device AddDevice(DeviceDto dto)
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
            return validDevice;
        }
        //同时请求时SQLite 的唯一约束冲突（错误码19）
        catch (Microsoft.EntityFrameworkCore.DbUpdateException ex)
       when (ex.InnerException is Microsoft.Data.Sqlite.SqliteException { SqliteErrorCode: 19 })
        {
            // 同时请求409
            throw new DuplicateIpException(dto.IpAddress, "数据库唯一索引拦截");
        }
    }
    //get take
    public List<Device> GetDevices(int? take)
    {
        // 📌 业务防线：拦截小于等于 0 的参数，防止变成 500 错误，直接返回 400
        if (take.HasValue && take.Value <= 0)
            throw new BadRequestException("take 参数不能小于等于 0");
        // 📌 核心知识点：AsQueryable 只是拼 SQL 条件，此时并未去查库
        // 先排序再截断：不写 OrderBy 的话，Take 拿到哪几条由执行计划决定，分页会重复或漏数据
        var query = _db.Devices.OrderBy(d => d.Id).AsQueryable();
        if (take.HasValue)
            query = query.Take(take.Value);
        // 📌 扣动扳机：ToList() 才会真正生成 SQL 并发给数据库执行
        return query.ToList();
    }
    //get id，允许null
    public Device? GetDeviceById(int id)
    {
        //null就不KeyNotFoundException,浪费性能,null是正常的业务结果
        return _db.Devices.Find(id);
    }
}