namespace AlarmApi.Dtos;
// 📌 DTO (数据传输对象)：纯数据壳子，专门用来接收 JSON，防空指针、防模型绑定崩溃
public class DeviceCreateDto
{
    public string Name { get; set; } = string.Empty;
    public string IpAddress { get; set; } = string.Empty;
}

