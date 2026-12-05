namespace AlarmApi.life;

public class SingletonProbe
{
    public Guid Id { get; } = Guid.NewGuid();
}

public class ScopedProbe
{
    public Guid Id { get; } = Guid.NewGuid();
}

public class TransientProbe
{
    public Guid Id { get; } = Guid.NewGuid();
}
