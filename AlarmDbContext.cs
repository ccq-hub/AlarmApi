using Microsoft.EntityFrameworkCore;

public class AlarmDbContext : DbContext
{
    // 必须要有这个构造函数，接收外部配置
    public AlarmDbContext(DbContextOptions<AlarmDbContext> options) : base(options) { }

    // 告诉 EF Core 你要建一张叫 Devices 的表
    public DbSet<Device> Devices { get; set; }
}