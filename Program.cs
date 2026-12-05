using AlarmApi.life;
using AlarmApi.Entities;
using AlarmApi.Middleware;
using AlarmApi.Services;
using Microsoft.EntityFrameworkCore;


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
builder.Services.AddSingleton<SingletonProbe>();
builder.Services.AddScoped<ScopedProbe>();
builder.Services.AddTransient<TransientProbe>();
// 开业！封存所有配置
var app = builder.Build();

// ==========================================
// 📌 2. 开业后的系统接线 (必须在 Build 之后)
// ==========================================
if (app.Environment.IsDevelopment()) app.MapOpenApi();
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
        dbContext.Devices.Add(new Device(1, "大门摄像头", "192.168.1.100"));
        dbContext.Devices.Add(new Device(2, "烟雾报警器", "192.168.1.101"));
        dbContext.Devices.Add(new Device(3, "红外传感器", "192.168.1.102"));
        dbContext.SaveChanges();
    }
}

// 正式开门迎客，死等请求
app.Run();


