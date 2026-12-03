using Microsoft.EntityFrameworkCore;
using AlarmApi.Entities;

public class AlarmDbContext : DbContext
{
    // 必须要有这个构造函数，接收外部配置
    public AlarmDbContext(DbContextOptions<AlarmDbContext> options) : base(options) { }

    // 告诉 EF Core 你要建一张叫 Devices 的表
    public DbSet<Device> Devices { get; set; }
    public DbSet<Alarm> Alarms { get; set; }

    // 📌重写方法，配置唯一约束
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<Device>()
        .HasIndex(d => d.IpAddress)
        .IsUnique();

        //配置1对n关系和删除限制
        modelBuilder.Entity<Device>()
       .HasMany<Alarm>()
       .WithOne()
       .HasForeignKey(a => a.DeviceId)
       .OnDelete(DeleteBehavior.Restrict);
    }
}