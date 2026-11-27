
using Microsoft.AspNetCore.Mvc;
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

app.MapPost("/api/devices", IResult ([FromBody] DeviceDto newDeviceDto, AlarmDbContext db) =>
{
    try
    {
        // 1. 在这里手动触发安检门！
        // 如果 DTO 里的 IP 是 "abc"，这行代码会当场抛出 ArgumentException
        // 因为我们在 try 里面，这次它绝对跑不掉！
        var validDevice = new Device(newDeviceDto.Id, newDeviceDto.Name, newDeviceDto.IpAddress);

        // 2. 安检通过，存入数据库
        db.Devices.Add(validDevice);
        db.SaveChanges();

        return Results.Created($"/api/devices/{validDevice.Id}", validDevice);
    }
    catch (ArgumentException ex)
     //catch (Exception ex)
    {
        // 3. 完美拦截，返回 400！
        return Results.BadRequest(new { error = ex.Message });
    }
});


app.Run();
// 这个类专门用来接收前端发来的 JSON，没有任何限制
public class DeviceDto
{
    public int Id { get; set; }
    public string Name { get; set; }
    public string IpAddress { get; set; }
}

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