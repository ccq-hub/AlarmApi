namespace AlarmApi.Entities;
// 用于接收 SqlQueryRaw 结果的数据模具
public class DeviceStat
{
    public string DeviceName { get; set; } = string.Empty;
    public int AlarmCount { get; set; }
}