using AlarmApi.Exceptions;

namespace AlarmApi.Entities;
// 📌 Entity (数据库实体)：带强校验的保安，内网防护
public class Device
{
    // ==========================================
    // 📌 1. 属性：私有 set，防外部乱改主键
    // ==========================================
    public int Id { get; private set; } // 📌 私有 set：防外部乱改主键
    public string Name { get; private set; }
    public string IpAddress { get; private set; }

    // 📌 给 EF Core 留的暗门：它从数据库读数据时，需要无参构造捏空壳
    // ==========================================
    // 📌 2. EF 暗门：读库时用无参构造捏空壳
    // ==========================================
    private Device()
    {
        Name = string.Empty;
        IpAddress = string.Empty;
    }

    // 📌 给程序员用的光明正大的门：强制走安检
    // ==========================================
    // 📌 3. 安检门：五道校验，不合格就抛，对象都造不出来
    // ==========================================
    // 1防空 2防段数 3字符集 4前导零 5越界
    public Device(int id, string name, string ipAddress)
    {
        Validate(name, ipAddress);
        this.Id = id;
        this.Name = name;
        this.IpAddress = ipAddress;
    }
    public void Update(string name, string ipAddress)
    {
        Validate(name, ipAddress);
        this.Name = name;
        this.IpAddress = ipAddress;
    }
    private void Validate(string name, string ipAddress)
    {
        // 1. 防空
        if (string.IsNullOrWhiteSpace(name)) throw new BadRequestException("设备名称不能为空");
        if (string.IsNullOrWhiteSpace(ipAddress)) throw new BadRequestException("IP 不能为空或纯空格");

        // 2. 防段数
        var parts = ipAddress.Split('.');
        if (parts.Length != 4) throw new BadRequestException($"IP 格式不合法：{ipAddress}（必须是4段）");

        // 3. 字符集、前导零、越界
        foreach (var part in parts)
        {
            if (part.Length == 0 || part.Length > 3 || !part.All(char.IsAsciiDigit))
                throw new BadRequestException($"IP 格式不合法：{ipAddress}（包含非法字符）");

            if (part.Length > 1 && part.StartsWith('0'))
                throw new BadRequestException($"IP 格式不合法：{ipAddress}（不允许包含前导零）");

            int num = int.Parse(part);
            if (num < 0 || num > 255) throw new BadRequestException($"IP 格式不合法：{ipAddress}（数字越界）");
        }

    }
}
