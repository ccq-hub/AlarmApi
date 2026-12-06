using AlarmApi.Dtos;
using AlarmApi.Entities;
using AlarmApi.Exceptions;

namespace AlarmApi.Services;

public class AlarmsServices
{
    private readonly AlarmDbContext _db;
    public AlarmsServices(AlarmDbContext db)
    {
        _db = db;
    }
    //keyset pagination
    public PagedResult<AlarmDto> GetAlarms(int? deviceId, int? take, int? beforeId = null)
    {
        if (deviceId.HasValue && deviceId.Value <= 0)
            throw new BadRequestException("deviceId 参数不能小于等于 0");

        if (take.HasValue && take.Value <= 0)
            throw new BadRequestException("take 参数不能小于等于 0");

        if (take.HasValue && take.Value > 100)
            throw new BadRequestException("take 参数不能超过 100");

        var query = _db.Alarms.OrderByDescending(d => d.Id).AsQueryable();

        if (deviceId.HasValue)
            query = query.Where(d => d.DeviceId == deviceId.Value);

        if (beforeId.HasValue)
            query = query.Where(d => d.Id < beforeId.Value);

        int limit = take ?? 10;

        var list = query.Take(limit + 1)
        .Select(a => new AlarmDto
        {
            Id = a.Id,
            DeviceId = a.DeviceId,
            Message = a.Message,
            CreatedAt = a.CreatedAt
        })
        .ToList();
        bool hasMore = list.Count > limit;
        if (hasMore) list.RemoveAt(list.Count - 1);

        return new PagedResult<AlarmDto>
        {
            HasMore = hasMore,
            Items = list
        };
    }

}