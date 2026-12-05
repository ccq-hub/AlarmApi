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
    public List<Alarm> GetAlarms(int? take, int? beforeId = null)
    {

        if (take.HasValue && take.Value <= 0)
            throw new BadRequestException("take 参数不能小于等于 0");

        var query = _db.Alarms.OrderByDescending(d => d.Id).AsQueryable();

        if (beforeId.HasValue)
            query = query.Where(d => d.Id < beforeId.Value);

        int limit = take ?? 10;

        return query.Take(limit).ToList();
    }
}