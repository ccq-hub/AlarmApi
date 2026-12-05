using Microsoft.AspNetCore.Mvc;
using AlarmApi.life;
namespace AlarmApi.Controllers;

[ApiController]
[Route("api/[controller]")]
public class ProbeController : ControllerBase
{
    private readonly SingletonProbe _singleton;
    private readonly ScopedProbe _scoped;
    private readonly TransientProbe _transient;
    private readonly IServiceProvider _sp;
    public ProbeController(
       SingletonProbe singleton,
        ScopedProbe scoped,
        TransientProbe transient,
        IServiceProvider sp
        )
    {
        _singleton = singleton;
        _scoped = scoped;
        _transient = transient;
        _sp = sp;
    }
    [HttpGet]
    public IActionResult Get()
    {
        var singleton2 = _sp.GetRequiredService<SingletonProbe>();
        var scoped2 = _sp.GetRequiredService<ScopedProbe>();
        var transient2 = _sp.GetRequiredService<TransientProbe>();
        return Ok(new
        {
            singleton = new
            {
                构造注入 = _singleton.Id,
                再取一次 = singleton2.Id,
                相同 = _singleton.Id == singleton2.Id
            },
            scoped = new
            {
                构造注入 = _scoped.Id,
                再取一次 = scoped2.Id,
                相同 = _scoped.Id == scoped2.Id
            },
            transient = new
            {
                构造注入 = _transient.Id,
                再取一次 = transient2.Id,
                相同 = _transient.Id == transient2.Id
            }
        });
    }
}