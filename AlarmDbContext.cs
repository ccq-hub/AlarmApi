using Microsoft.EntityFrameworkCore;
using AlarmApi.Entities;

public class AlarmDbContext : DbContext
{
    // 必须要有这个构造函数，接收外部配置
    // ==========================================
    // 📌 1. 人事：构造函数必须接 options，由容器调用
    // ==========================================
    public AlarmDbContext(DbContextOptions<AlarmDbContext> options) : base(options) { }

    // 告诉 EF Core 你要建一张叫 Devices 的表
    // ==========================================
    // 📌 2. 表映射：两个 DbSet 就是两张表
    // ==========================================
    public DbSet<Device> Devices { get; set; }
    public DbSet<Alarm> Alarms { get; set; }

    // 📌重写方法，配置唯一约束
    // ==========================================
    // 📌 3. 约束：唯一索引、一对多外键、删除行为
    // ==========================================
    // 这些规则只在建库时生效，已存在的库不会自动变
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