using AlarmApi.life;
using AlarmApi.Entities;
using AlarmApi.Middleware;
using AlarmApi.Services;
using Microsoft.EntityFrameworkCore;
using Scalar.AspNetCore;


var builder = WebApplication.CreateBuilder(args);

// ==========================================
// 📌 1. 开业前的基建与人事配置 (必须在 Build 之前)
// ==========================================
// 注册数据库
builder.Services.AddDbContext<AlarmDbContext>(options =>
    options.UseSqlite("Data Source=alarm.db"));

// 注册大厨 (Service)
builder.Services.AddScoped<DeviceService>();
builder.Services.AddScoped<AlarmsServices>();

// 注册大堂经理 (Controller)
builder.Services.AddControllers();

// 注册生成 API 文档的能力 (买画图纸的工具)
builder.Services.AddOpenApi();
builder.Services.AddSingleton<SingletonProbe>();
builder.Services.AddScoped<ScopedProbe>();
builder.Services.AddTransient<TransientProbe>();
// 开业！封存所有配置
var app = builder.Build();

// ==========================================
// 📌 2. 开业后的系统接线 (必须在 Build 之后)
// ==========================================
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();            // JSON 地图：/openapi/v1.json
    app.MapScalarApiReference(); // 能点的界面：/scalar/v1
}
app.UseMiddleware<GlobalExceptionMiddleware>();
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
        dbContext.Devices.AddRange
        (
        new Device(1, "大门摄像头", "192.168.1.100"),
        new Device(2, "烟雾报警器", "192.168.1.101"),
        new Device(3, "红外传感器", "192.168.1.102"),
        new Device(4, "红外传感器2号", "192.168.1.103"),
         new Device(5, "大门摄像头2号", "192.168.1.104")
        );

        dbContext.SaveChanges();
    }
    if (!dbContext.Alarms.Any())
    {
        dbContext.Alarms.AddRange
        (
            new Alarm { DeviceId = 1, Message = "警告：检测到人员徘徊" },
            new Alarm { DeviceId = 2, Message = "危险：烟雾浓度过高" },
            new Alarm { DeviceId = 1, Message = "提示：大门未关紧" },
            new Alarm { DeviceId = 3, Message = "提示：红外传感器被遮挡" },
            new Alarm { DeviceId = 2, Message = "危险：温度异常升高" },
            new Alarm { DeviceId = 1, Message = "提示：摄像头画面模糊" },
            new Alarm { DeviceId = 3, Message = "警告：红外连接断开" },
            new Alarm { DeviceId = 2, Message = "提示：烟雾浓度恢复正常" },
            new Alarm { DeviceId = 1, Message = "提示：系统重启完成" },
            new Alarm { DeviceId = 3, Message = "警告：设备离线" }
        );

        dbContext.SaveChanges();
    }
}

// ==========================================
// 📌 4. 开门营业：阻塞在这里，死等请求
// ==========================================
// 启动流程到此结束，这行之后不返回
// 正式开门迎客，死等请求
app.Run();


