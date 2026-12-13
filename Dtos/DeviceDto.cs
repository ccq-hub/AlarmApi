namespace AlarmApi.Dtos;
// 📌 DTO：出参，用于向前端展示数据，隐藏数据库敏感字段。
public class DeviceDto
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string IpAddress { get; set; } = string.Empty;

}

