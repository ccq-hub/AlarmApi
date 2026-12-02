using AlarmApi.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Data.Sqlite;

var builder = WebApplication.CreateBuilder(args);

// ==========================================
// 📌 1. 开业前的基建与人事配置 (必须在 Build 之前)
// ==========================================
// 注册数据库
builder.Services.AddDbContext<AlarmDbContext>(options =>
    options.UseSqlite("Data Source=alarm.db"));

// 注册大厨 (Service)
builder.Services.AddScoped<DeviceService>();

// 注册大堂经理 (Controller)
builder.Services.AddControllers();
// 注册生成 API 文档的能力 (买画图纸的工具)
builder.Services.AddOpenApi();

// 开业！封存所有配置
var app = builder.Build();

// ==========================================
// 📌 2. 开业后的系统接线 (必须在 Build 之后)
// ==========================================
if (app.Environment.IsDevelopment()) app.MapOpenApi();

// 开启总台路由，允许请求进入 Controller
app.MapControllers();

// 健康检查
app.MapGet("/api/health", () => new { status = "ok", service = "AlarmApi" });

// ==========================================
// 📌 3. 启动前做一点清洁工作（建库与种子数据）
// ==========================================
using (var scope = app.Services.CreateScope())
{
    var dbContext = scope.ServiceProvider.GetRequiredService<AlarmDbContext>();
    dbContext.Database.EnsureCreated();

    if (!dbContext.Devices.Any())
    {
        dbContext.Devices.Add(new Device(1, "大门摄像头", "192.168.1.100"));
        dbContext.Devices.Add(new Device(2, "烟雾报警器", "192.168.1.101"));
        dbContext.Devices.Add(new Device(3, "红外传感器", "192.168.1.102"));
        dbContext.SaveChanges();
    }
}

// 正式开门迎客，死等请求
app.Run();

// ==========================================
// 📌 模型定义区
// ==========================================
// 用于接收 SqlQueryRaw 结果的数据模具
public class DeviceStat
{
    public string DeviceName { get; set; } = string.Empty;
    public int AlarmCount { get; set; }
}
//告警信息
public class Alarm
{
    public int Id { get; set; }
    public int DeviceId { get; set; } // 外键：属于哪个设备
    public string Message { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; } = DateTime.Now;
}
// 📌 DTO (数据传输对象)：纯数据壳子，专门用来接收 JSON，防空指针、防模型绑定崩溃
public class DeviceDto
{
    public string Name { get; set; } = string.Empty;
    public string IpAddress { get; set; } = string.Empty;
}

// 📌 Entity (数据库实体)：带强校验的保安，内网防护
public class Device
{
    public int Id { get; private set; } // 📌 私有 set：防外部乱改主键
    public string Name { get; private set; }
    public string IpAddress { get; private set; }

    // 📌 给 EF Core 留的暗门：它从数据库读数据时，需要无参构造捏空壳
    private Device()
    {
        Name = string.Empty;
        IpAddress = string.Empty;
    }

    // 📌 给程序员用的光明正大的门：强制走安检
    public Device(int id, string name, string ipAddress)
    {
        // 1. 防空
        if (string.IsNullOrWhiteSpace(name)) throw new ArgumentException("设备名称不能为空");
        if (string.IsNullOrWhiteSpace(ipAddress)) throw new ArgumentException("IP 不能为空或纯空格");

        // 2. 防段数
        var parts = ipAddress.Split('.');
        if (parts.Length != 4) throw new ArgumentException($"IP 格式不合法：{ipAddress}（必须是4段）");

        // 3. 字符集、前导零、越界
        foreach (var part in parts)
        {
            if (part.Length == 0 || part.Length > 3 || !part.All(char.IsAsciiDigit))
                throw new ArgumentException($"IP 格式不合法：{ipAddress}（包含非法字符）");

            if (part.Length > 1 && part.StartsWith('0'))
                throw new ArgumentException($"IP 格式不合法：{ipAddress}（不允许包含前导零）");

            int num = int.Parse(part);
            if (num < 0 || num > 255) throw new ArgumentException($"IP 格式不合法：{ipAddress}（数字越界）");
        }

        this.Id = id;
        this.Name = name;
        this.IpAddress = ipAddress;
    }
}
