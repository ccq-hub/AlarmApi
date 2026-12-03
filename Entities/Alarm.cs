namespace AlarmApi.Entities;
//告警信息
public class Alarm
{
    public int Id { get; set; }
    public int DeviceId { get; set; } // 外键：属于哪个设备
    public string Message { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; } = DateTime.Now;
}