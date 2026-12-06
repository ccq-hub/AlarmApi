# 项目骨架与文件标签

> 这份文件回答一个问题：**随便点开一个文件，我能不能三秒内说出它是干什么的、谁在调它、改它会把谁弄坏。**
>
> 它不记进度（那是 MAP.md），不记学习心得（那是 LAYERS.md），只记骨架。

---

## 一、先看一根杆子：一个请求怎么走完

```
浏览器 / curl / .http 文件
        │
        ▼
  Kestrel（监听 localhost:5131）
        │
        ▼  ┌───────────── 中间件管线，由 Program.cs 决定顺序 ─────────────┐
        │  │                                                              │
        │  │  ① GlobalExceptionMiddleware                                 │
        │  │     一进来先 try { await _next(context); }                   │
        │  │     然后"蹲在门口"，等后面所有环节跑完                        │
        │  │                                                              │
        │  │  ② 路由匹配：看 URL 属于哪个 Controller 的哪个 Action         │
        │  │                                                              │
        │  │  ③ [ApiController] 帮忙：把 ?take=10 绑到参数、把 JSON       │
        │  │     绑到 DTO、自动做一次模型校验                              │
        │  └──────────────────────────────────────────────────────────────┘
        │
        ▼
   Controller        ← 只做三件事：接参数、调 Service、把结果装进 ApiResult
        │
        ▼
    Service          ← 真正做判断：参数合不合法、数据在不在、该抛什么异常
        │
        ▼
   AlarmDbContext    ← EF Core 的入口，DbSet 就是"表"
        │
        ▼
   SQLite（alarm.db）

  返回值沿原路倒着回来：
  Service → Controller → ApiResult<T> 序列化成 JSON → 客户端
```

**中间那条"倒着回来"的路，就是异常走的路。**

Service 里 `throw new BadRequestException(...)`，并不会直接变成 400——它是**顺着调用栈往上冒**，一路冒回 ① 那个 `try`，被中间件接住，才翻译成 400 + 统一返回体。所以 Controller 里不需要 try-catch：不是没人管，是有人在上游统一管。

---

## 二、标签体系：七种杆子

| 标签 | 管什么 | 一句话判断 |
|---|---|---|
| `[入口]` | 程序怎么启动、依赖怎么来 | 只在启动时跑一次 |
| `[路由]` | 收请求、发响应 | 写了 `[HttpGet]` 这种特性 |
| `[业务]` | 判断对错、决定做什么 | 里面有 `if` 和 `throw` |
| `[数据]` | 表结构、字段、关系 | 提到 `DbSet` / `Entity` |
| `[契约]` | 进出的数据长什么样 | 只有属性，没有方法体 |
| `[横切]` | 所有请求都会路过的一关 | 不在任何一条业务线上，但谁都要过 |
| `[工具]` | 不参与运行时的辅助 | 删掉它程序照样跑 |

---

## 三、逐根杆子贴标签

### [入口] 启动与配置

- **`Program.cs`** — 全项目唯一的组装车间。建 builder、注册 DI、挂中间件、写种子数据、`app.Run()`。
  - 改它会影响：**整个程序的启动行为**。中间件顺序写反、DI 少注册一个，都是它的问题。
  - 注意：中间件顺序 = 执行顺序。`UseMiddleware<GlobalExceptionMiddleware>()` 必须在 `MapControllers()` **之前**，否则它站在路由器后面，永远看不到 Controller 抛的异常形状（虽然异常仍会冒到它，但那时响应头可能已经开始写了）。

- **`appsettings.json` / `appsettings.Development.json`** — 连接串、日志级别。
  - 改它会影响：数据库连哪儿、日志吐多少。

- **`Properties/launchSettings.json`** — `dotnet run` 时读的端口与环境变量。
  - 改它会影响：**只有 `dotnet run` 认它**，直接双击 exe 不认（那时走默认 5000）。

- **`AlarmApi.csproj`** — 目标框架、包引用。
  - 改它会影响：整棵依赖树，最容易引发版本打架。

### [路由] 收请求的那一层

- **`Controllers/AlarmsController.cs`** — `GET /api/alarms`。接 `deviceId / take / beforeId` 三个参数，转发给 `AlarmsServices`，包成 `ApiResult<PagedResult<AlarmDto>>`。
- **`Controllers/DevicesController.cs`** — 设备三件套：列表、按 ID 查、新增（201 + Location）。
- **`Controllers/ProbeController.cs`** — DI 生命周期探针，路由 `/api/Probe`（`[controller]` 占位符生成大写 P）。**这是实验脚手架，不是业务接口。**

这一层的共同规矩：**没有 `db.`，没有 `using Microsoft.EntityFrameworkCore`，没有 try-catch。**

### [业务] 做判断的那一层

- **`Services/AlarmsService.cs`**（类名 `AlarmsServices`，多个 s，历史遗留）— 告警查询。参数校验 → 拼查询 → 投影 DTO → 取 `limit+1` 条探 hasMore。
- **`Services/DeviceService.cs`** — 设备业务。IP 查重、格式校验、增删查。

这一层的共同规矩：**不认识 `IActionResult`，不认识 HTTP 状态码。** 只认识"这事不对，该抛什么异常"。

### [数据] 表和字段

- **`AlarmDbContext.cs`** — 两个 `DbSet`（Devices / Alarms）+ `OnModelCreating` 里的唯一索引和外键规则。
  - 改它会影响：**下次建库时的表结构**。已经存在的库不会自动变，要么删库重建，要么写迁移。
- **`Entities/Device.cs`** — 设备实体，`IpAddress` 的格式校验放在构造函数里（非法就抛，对象都造不出来）。
- **`Entities/Alarm.cs`** — 告警实体。

### [契约] 进出的数据长什么样

- **`Common/ApiResult.cs`** — 统一外壳 `{code, message, data}`。成功 `code=0`，失败 `code` 与 HTTP 状态码同值。
- **`Dtos/AlarmsDto.cs`** — 告警出参（Id / DeviceId / Message / CreatedAt）。
- **`Dtos/PagedResult.cs`** — 分页壳 `{hasMore, items}`。
- **`Dtos/DeviceDto.cs`** — 设备入参（POST 用）。
- **`Dtos/DeviceStat.cs`** — 为 `SqlQueryRaw` 准备的结果模具，**目前没有调用方**，属于预留。

这一层的规矩：**只有属性，没有逻辑**。DTO 里不要写业务判断，那是 Service 的活。

### [横切] 谁都绕不过的一关

- **`Middleware/GlobalExceptionMiddleware.cs`** — 全局异常翻译官。认 `DuplicateIpException → 409`、`BadRequestException → 400`、其余 `→ 500`，顺带按 4xx/5xx 区分日志级别。
  - 改它会影响：**所有接口的错误返回**，一处写错全站跟着错。
- **`Exceptions/BadRequestException.cs`** — 调用方输错了（参数、格式）。翻译成 400。
- **`Exceptions/DuplicateIpException.cs`** — 业务规则冲突（IP 已存在）。翻译成 409。

**为什么异常要分类型而不是直接抛 `Exception`：** 中间件靠类型决定状态码。全抛 `Exception`，那所有错误都只能变 500，前端分不清"我传错了"还是"服务器炸了"。

### [工具] 不跑也能活

- **`tools/smoke.ps1`** — 冒烟回归。断言状态码和关键字段，`exit $failed` 供 CI 用。
- **`AlarmApi.http`** — 手点接口的请求集，VS Code 里直接发。
- **`LifecycleProbes.cs`** — DI 探针的三个空壳类（Singleton / Scoped / Transient），只为验证对象 Id 是否相同。

### [文档] 只给自己看

`docs/MAP.md`（现在是什么）、`docs/ARCH.md`（本文件，骨架）、`docs/LAYERS.md`（分层心得）、`docs/DECISIONS.md`（为什么这么选）、`docs/PITFALLS.md`（踩过什么坑）、`docs/REVIEW.md`（执行流程）、`docs/CAREER.md`（长期方向）、`docs/evidence/`（证据仓库）。

---

## 四、加一个新接口，按这个顺序动文件

**从上往下改，改一层验一层。** 顺序错了最容易出"编译过了但跑不通"。

1. **`Entities/`** — 只有需要新表时才动。已有表就跳过。
2. **`Dtos/`** — 先定出入参长什么样。**先定形状，再写实现**，否则写着写着一路改。
3. **`Services/`** — 业务判断放这里。参数校验、查库、投影，全在这一层。
4. **`Controllers/`** — 最后才加路由。此时 Service 已经能单独跑了。
5. **`Program.cs`** — 只有新增了 Service（要注册 DI）或新增 DbSet 才动。
6. **`tools/smoke.ps1`** — 加断言。**改完接口不补断言，等于没验过。**

一个反例说明顺序为什么重要：先写 Controller 再写 Service，你会不自觉地把判断塞进 Controller（"反正就在手边"），三个月后分层的意义就没了。

---

## 五、每层的红线

这些不是"建议"，是**违反了就说明分层已经开始烂**的信号：

- `Controllers/` 里出现 `db.`、`using Microsoft.EntityFrameworkCore`、`try { } catch { }` → 业务漏到路由层了
- `Services/` 里出现 `IActionResult`、`StatusCode(400)`、`Request` → HTTP 漏到业务层了
- `Dtos/` 里出现 `if`、`throw`、数据库查询 → 契约定型被污染了
- `Middleware/` 里出现 `using AlarmApi.Services` → 横切层开始认识具体业务了
- `Entities/` 里出现 `HttpContext` → 实体被绑死在 Web 上了

---

## 六、现在这三处挂在那儿

标出来不是让你马上改，是让你知道"这里有根没拧紧的螺丝"：

1. **`ProbeController` + `LifecycleProbes.cs`** — 实验脚手架。DI 实证已经出具结论（见 LAYERS 第十三章），删不删取决于你还想不想复现。留着不害事，但答辩时要能说清"这是验证用的，不是业务接口"。
2. **`Dtos/DeviceStat.cs`** — 没有调用方。当初为 `SqlQueryRaw` 准备的模具，现在是一条断头路。
3. **`DevicesController.GetDevices` 直接返回 `List<Device>` 实体** — 而 `AlarmsController` 已经投影成 `AlarmDto` 了。同样是列表接口，一个吐实体一个吐 DTO，**规范不一致**。实体带导航属性、带内部字段，将来实体一改，接口契约跟着被动变。要统一的话，给设备也做个 `DeviceListItemDto`。

---

## 七、三秒钟自测

下次打开一个没见过的文件，先别看方法体，只看三样：

1. **`namespace` 是什么** → 立刻知道属于哪层
2. **`using` 里有没有 `EntityFrameworkCore` / `AspNetCore.Mvc`** → 立刻知道有没有越界
3. **类里有没有 `DbSet` / `IActionResult` / `throw`** → 立刻知道它在这一层该干什么

答得上来，标签就算贴稳了。

*建立于 2026-12-06，对应提交 d3477dc。*