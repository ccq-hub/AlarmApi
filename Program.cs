using Microsoft.EntityFrameworkCore;
using Microsoft.Data.Sqlite;

var builder = WebApplication.CreateBuilder(args);

// 📌 1. 注册数据库：告诉系统用 SQLite，数据库文件叫 alarm.db
builder.Services.AddDbContext<AlarmDbContext>(options =>
    options.UseSqlite("Data Source=alarm.db"));

builder.Services.AddOpenApi();
var app = builder.Build();

// 📌 2. 启动前初始化：因为这是全局启动，没 HTTP 请求，必须手动 CreateScope 拿实例
using (var scope = app.Services.CreateScope())
{
    //单独开一个临时作用域（包间），向系统强制索要一个已经注册好的服务实例
    var dbContext = scope.ServiceProvider.GetRequiredService<AlarmDbContext>();

    // 📌 EnsureCreated：数据库不存在就建库建表（注意：不推荐用于生产环境，只用于开发）
    dbContext.Database.EnsureCreated();

    // 📌 种子数据：Any() 守卫，保证只有数据库为空时才插入，防止重复插入
    if (!dbContext.Devices.Any())
    {
        dbContext.Devices.Add(new Device(1, "大门摄像头", "192.168.1.100"));
        dbContext.Devices.Add(new Device(2, "烟雾报警器", "192.168.1.101"));
        dbContext.Devices.Add(new Device(3, "红外传感器", "192.168.1.102"));
        dbContext.SaveChanges(); // 📌 必须调它才会真正落盘
    }

    // 说明：50 万条造数代码与索引三档压测代码已于 2026-12-01 移出启动流程，
    // 存档见 docs/benchmark/索引对比实验.md（每次启动都 DROP/CREATE 索引不适合留在主路径）。
}

if (app.Environment.IsDevelopment()) app.MapOpenApi();

// 📌 3. 健康检查接口（无参数，直接返回匿名对象）
app.MapGet("/api/health", () => new { status = "ok", service = "AlarmApi" });

// 📌 4. GET 列表接口：查库 + take 边界防御 + 延迟执行
app.MapGet("/api/devices", IResult (AlarmDbContext db, int? take) =>
{
    // 📌 业务防线：拦截小于等于 0 的参数，防止变成 500 错误，直接返回 400
    if (take.HasValue && take.Value <= 0)
        return Results.BadRequest(new { error = "take 参数不能小于等于 0" });

    // 📌 核心知识点：AsQueryable 只是拼 SQL 条件，此时并未去查库
    var query = db.Devices.AsQueryable();
    if (take.HasValue) query = query.Take(take.Value);

    // 📌 扣动扳机：ToList() 才会真正生成 SQL 并发给数据库执行
    var devices = query.ToList();
    return Results.Ok(devices);
});

// 📌 5. GET 按 ID 查询：兑现 201 Created 响应头里的地址（防止前端点进去404）
app.MapGet("/api/devices/{id}", IResult (int id, AlarmDbContext db) =>
{
    var device = db.Devices.Find(id); // 📌 Find 是专门按主键查的方法，性能极高
    if (device == null) return Results.NotFound(new { error = $"找不到 ID 为 {id} 的设备" });
    return Results.Ok(device);
});

// 📌 6. POST 新增：DTO 接收防爆炸 + 手动安检 + 主键交由数据库生成
app.MapPost("/api/devices", IResult (DeviceDto newDeviceDto, AlarmDbContext db) =>
{
    // IP 有没有被占用？如果占用了，直接返回 409 Conflict（冲突）
    if (db.Devices.Any(d => d.IpAddress == newDeviceDto.IpAddress))
    {
        return Results.Conflict(new { error = "这个 IP 已经被占用了，请换一个！(接口层拦截)" });
    }

    try
    {
        // 📌 神级防线：这里传 0 代表主键由数据库自增分配，不由前端决定
        // 📌 这一行会触发 Device 构造函数里的安检（如果 IP 或 Name 错，会抛异常）
        var validDevice = new Device(0, newDeviceDto.Name, newDeviceDto.IpAddress);

        db.Devices.Add(validDevice);
        db.SaveChanges();

        // 📌 返回 201 Created，并在 Header 的 Location 中附带查询该设备的 URL
        return Results.Created($"/api/devices/{validDevice.Id}", validDevice);
    }
    catch (ArgumentException ex) // 📌 精准捕获：只抓业务参数异常，不抓数据库底层异常
    {
        return Results.BadRequest(new { error = ex.Message }); // 拦截为 400，防止变 500
    }
    // 如果刚好有两个人同时发请求，第一层没拦住，数据库的唯一索引会拦下第二个.精准捕获：必须是 SQLite 的唯一约束冲突（错误码19）
    catch (DbUpdateException ex) when (ex.InnerException is SqliteException { SqliteErrorCode: 19 })
    {
        return Results.Conflict(new { error = "这个 IP 已经被占用了！(数据库层拦截)" });
    }
});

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
