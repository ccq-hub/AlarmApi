
using Microsoft.EntityFrameworkCore; // 👈 加在这

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddDbContext<AlarmDbContext>(options =>
    options.UseSqlite("Data Source=alarm.db"));
// Add services to the container.
// Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi
builder.Services.AddOpenApi();


var app = builder.Build();
// ... 前面的代码保持不变 ...

// 就加在这里（在 app.Run() 上面）
using (var scope = app.Services.CreateScope())
{
    
    // 从作用域里拿到数据库管理员
    var dbContext = scope.ServiceProvider.GetRequiredService<AlarmDbContext>();
     // 强制建库建表！
    dbContext.Database.EnsureCreated(); 
    if (!dbContext.Devices.Any())
    {
        dbContext.Devices.Add( new Device(1, "大门摄像头", "192.168.1.100"));
        dbContext.Devices.Add( new Device(2, "烟雾报警器", "192.168.1.101"));
        dbContext.Devices.Add( new Device(3, "红外传感器", "192.168.1.102"));
        dbContext.SaveChanges();
    }
    
   
}


// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.MapGet("/api/health", () => new
{
    status = "ok",
    service = "AlarmApi",
    time = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"),
    version = "v0.1"
})
.WithName("GetHealth");

// 这个放在 app.Run() 的上面
// 1. 把 MapGet 改成带大括号的完整写法，以便返回不同的 HTTP 状态码
app.MapGet("/api/devices", IResult (AlarmDbContext db, int? take) => 
{
    // 拦截非法参数：如果传了值，且小于0，直接返回 400
    if (take.HasValue && take.Value <= 0)
    {
        // Results.BadRequest 会自动把状态码设为 400，并把你给的对象转成 JSON
        return Results.BadRequest(new { error = "take 参数不能小于等于 0" });
    }
    var quary = db.Devices.AsQueryable();
    if (take.HasValue)
    {
        quary = quary.Take(take.Value);
    }
    var devices = quary.ToList();
    
    
    // Results.Ok 会自动把状态码设为 200，并转成 JSON
    return Results.Ok(devices);
});
// ========= 临时安检测试区（测完就删） =========
Console.WriteLine("--- 开始安检测试 ---");

void TestIP(string? testIp)
{
    try
    {
        // 尝试创建对象
        var d = new Device(99, "测试设备", testIp!);
        Console.WriteLine($"✅ 通过：{testIp}");
    }
    catch (Exception ex)
    {
        // 捕获异常，打印出红色的错误信息
        Console.WriteLine($"❌ 拦截：{ex.Message}");
    }
}

// 1 条合法，5 条非法（死里测）
TestIP("192.168.1.103"); // 合法
TestIP("");              // 空串
TestIP(null);            // null
TestIP("192.168.1");     // 段数不够
TestIP("256.1.1.1");     // 越界
TestIP("192.168.1.10O"); // 字母 O 伪装

Console.WriteLine("--- 测试结束 ---");
// ==============================================

app.Run();


public class Device
{
    // 问题4修改：把 Ip 改成 IpAddress
     public int Id { get; private set; }
    public string Name { get; private set; }
    public string IpAddress { get; private set; }
     // 🚪 给 EF Core 留的暗门（外部代码 new 不出来，但数据库内部能用）
    private Device() 
    { 
        Name = string.Empty;
        IpAddress = string.Empty;
    }

    // 问题4修改：参数名改成小写的 id, name, ipAddress
    public Device(int id, string name, string ipAddress)
    {
        // 问题1修改：改成 IsNullOrWhiteSpace
        if (string.IsNullOrWhiteSpace(ipAddress))
        {
            throw new ArgumentException("IP 不能为空或纯空格");
        }

        var parts = ipAddress.Split('.');
        if (parts.Length != 4)
        {
            throw new ArgumentException($"IP 格式不合法：{ipAddress}（必须是4段）");
        }

        foreach (var part in parts)
        {
            // 问题2修改：不用 TryParse，严格检查每个字符是不是数字，并检查长度
            if (part.Length == 0 || part.Length > 3 || !part.All(char.IsAsciiDigit))
            {
                throw new ArgumentException($"IP 格式不合法：{ipAddress}（包含非数字字符或段过长）");
            }
            
            // 转成数字查越界（此时肯定是纯数字了，直接 int.Parse 不会报错）
            int num = int.Parse(part);
            if (num < 0 || num > 255)
            {
                throw new ArgumentException($"IP 格式不合法：{ipAddress}（数字越界）");
            }
        }

        // 赋值
        this.Id = id;
        this.Name = name;
        this.IpAddress = ipAddress;
    }
}