namespace AlarmApi.Dtos;

public class PagedResult<T>
{
    public bool HasMore { get; set; } // 装“还有没有下一页”的信号
    public List<T> Items { get; set; } = new();// 装具体的数据（比如告警列表）

}