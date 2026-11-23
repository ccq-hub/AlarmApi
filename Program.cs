var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
// Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi
builder.Services.AddOpenApi();

var app = builder.Build();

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
app.MapGet("/api/devices", (int? take) =>  Getdevices(take));

app.Run();
List<Device>  Getdevices(int? take=null)
{
    // 用你刚写的构造函数，造三个假设备
    var devices = new List<Device>
    {
        new Device(1, "大门摄像头", "192.168.1.100"),
        new Device(2, "烟雾报警器", "192.168.1.101"),
        new Device(3, "红外传感器", "192.168.1.102")
    };
    if (take.HasValue && take.Value>=0)
    {
         return devices.Take(take.Value).ToList();
    }
    else
    {
         // 直接返回这个列表，框架会自动帮你转成 JSON 数组
    return devices; 
    }
}

public class Device
{
    public int Id { get; set; }
    public string Name { get; set; }
    public string Ip{ get; set; }
    public Device(int Id, string Name, string Ip)
    {
        this.Id = Id;
        this.Name = Name;
        this.Ip = Ip;
    }
}


