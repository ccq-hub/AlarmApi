namespace AlarmApi.Dtos;

public class AlarmDto
{
    public int Id { get; set; }
    public int DeviceId { get; set; } // 外键：属于哪个设备
    public string Message { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
}