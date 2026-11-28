# 决策与踩坑记录

> 每解决一个坑就加一条。三行：现象 / 原因 / 结论。写给三个月后的自己看。

---

## 001　改代码后编译失败：exe 被占用

- **现象**：`dotnet build` 报 `MSB3027 无法将 apphost.exe 复制到 AlarmApi.exe，文件被 AlarmApi(37488) 锁定`。
- **原因**：之前 `dotnet run` 起的进程还在跑，编译器写不进正在被执行的 exe。
- **结论**：改代码前先停服务（终端 Ctrl+C，或 VS 里点停止）。看到"文件被占用"先想这条，不要去改代码。

## 002　模板里没有 /api/health

- **现象**：`dotnet new webapi` 生成的项目只有 `/weatherforecast`，访问 `/api/health` 是 404。
- **原因**：模板只带示例预报接口，健康检查不是默认路由。
- **结论**：自己加一条 `app.MapGet("/api/health", ...)` 返回匿名对象即可，返回 JSON 由框架自动序列化。

## 003　git commit 被拒：作者身份缺失

- **现象**：`git commit` 提示需要配置 user.email / user.name，提交失败。
- **原因**：Git 要求每次提交记录作者信息，没配就不能存。
- **结论**：装机后一次性配 `git config --global user.name` / `user.email`。已提交后发现写错，用 `git commit --amend --reset-author` 修正（注意会重写提交号）。

## 004　winget 下载卡死

- **现象**：`winget install Git.Git` 长时间停在"正在下载"，TEMP 目录无落地文件。
- **原因**：winget 默认走 GitHub 直连，网络不通。
- **结论**：改用国内镜像（如 npmmirror）直接下载安装包，或换代理。不要在下载阶段反复重试。

## 005　PowerShell 里 dotnet 不在 PATH

- **现象**：脚本里敲 `dotnet` 报"不是内部或外部命令"，但终端里手敲能用。
- **原因**：工具进程的 PATH 与登录 shell 的 PATH 不完全一致。
- **结论**：脚本内一律用全路径 `& 'C:\Program Files\dotnet\dotnet.exe'`，不依赖 PATH。

## 006　Git 的日常边界（自己定的规则）

- **会用**：`status` / `add` / `commit` / `log` / `diff` / `restore`。
- **暂不学**：`branch` / `merge` / `rebase` / `stash` / `reset --hard`（一个人一个仓库时没有使用场景，学了就忘）。
- **红线**：`git reset --hard`、`git clean -fd`、`git push --force` 会直接删代码，执行前先确认。

## 007　take=0 的语义必须写进契约

- **现象**：`/api/devices?take=0` 返回 `[]`，`?take=-1` 也是 `[]`；前端分不清"库里没有设备"和"参数传错了"。
- **原因**：重构时把 lambda 里的 `take.HasValue && take.Value > 0` 搬丢，`Take(0)` 静默返回空序列、不抛异常；设计阶段也没写下 0 的含义。
- **结论**：定为 `take <= 0` 判非法，由处理函数返回 400（方法内 `throw` 只会变成 500）。边界值的含义必须落在文档里，否则下一个改代码的人只能靠猜。

## 008　Device 出生即合法：构造唯一入口 + 只读 + IP 校验

**决策**（三条，按重要性排）：

1. **构造唯一入口**：去掉隐式无参构造，所有实例只能由 `new Device(id, name, ip)` 三参构造创建，三条初始数据已改写成三参写法。理由是「无参构造能造出没有 IP 的脏对象」，从源头掐死这一条路。
2. **属性只读**：所有属性改成只读，校验全部集中在构造函数里。理由是「留 `{ get; set; }` 就等于留后门」，外部一句 `device.Ip = "abc"` 就能绕过安检；只读后对象出生即不可变。
3. **IP 校验用 `Split('.')` + `int.TryParse`**：不用 `IPAddress.TryParse`，因为它放行 `"192.168.1"` 这类三段简写，而要求是严格 IPv4（4 段、0–255、纯数字）。

**理由的共同点**：三条都在把「调用方要自觉」改成「类型系统强迫」——错的写法干脆编译不过或建不出对象。

**落地情况（2026-11-25 已全部改完）**：属性改为只读 `{ get; }`；空值判断改为 `IsNullOrWhiteSpace`；数字段不再用 `int.TryParse`，改为「长度 1–3 且逐字符判 ASCII 数字」，见 009。参数名改为 `id / name / ipAddress`，属性 `Ip` 改名 `IpAddress`。

> 教训留在这里：这份决策刚写完时，三条里只有一条在代码里真的做到了（构造唯一入口），另外两条是「写了但没改」。决策记录的价值在于她能被核对，写完必须回头对一遍代码。

---

## 009　IP 段一律按「ASCII 数字」判，弃用 `int.TryParse`

- **现象**：代码审查发现 `"192.168.1.+2"` 能建成 Device，`" 1"`、`"001"` 也能通过。
- **原因**：`int.TryParse` 的目标是「能不能转成整数」，它容忍前导空格、正号、前导零；而 IPv4 协议只允许 0–9 组成的十进制写法，两者目标不同，用它做校验等于放宽了契约。
- **结论**：每段改成三条判断——长度不为 0、长度不超过 3、每个字符都是 ASCII 数字，再 `int.Parse` 查 255 越界。段长检查顺带挡住 `192.168.1.0001` 这类四位写法，`int.Parse` 也就不会溢出了。

---

## 010　数据库初始化与查询的两条规矩

### 010-A　启动时用临时 Scope 建表，种子数据由 `Any()` 守卫

- **决策**：在 `app.Run()` 之前用 `app.Services.CreateScope()` 取一个临时的 `AlarmDbContext`，调用 `EnsureCreated()` 建表；随后用 `if (!db.Devices.Any())` 守卫插入初始三条数据，再 `SaveChanges()`。
- **为什么必须建 Scope**：`DbContext` 注册的生命周期是 Scoped，而 `app.Run()` 之前没有任何 HTTP 请求，也就没有请求作用域；直接向根容器索取会抛出「不能从根服务提供程序解析 Scoped 服务」。`CreateScope` 是自己伪造一个作用域，用完由 `using` 销毁，连接随之归还。
- **为什么放在 `app.Run()` 之前**：`Run()` 是阻塞调用，写在它之后的代码永远执行不到。
- **边界认知**：这套机制只适用于开发与测试。`Any()` 的语义是「**表为空才插**」，不是「缺哪条补哪条」，所以它**不会自愈**——手动删掉一条记录，重启也不会补回来。生产环境不应硬编码种子数据，应由初始化脚本或迁移（Migrations）承担。

### 010-B　查询基于 `IQueryable` 拼装，中途绝不物化

- **决策**：查询一律从 `IQueryable` 出发（`db.Devices.AsQueryable()`，或直接声明 `IQueryable<Device>`），中间允许叠加 `Where`、`OrderBy`、`Take`，**不中途调用 `ToList`**；只在链条末尾物化一次。
- **为什么要显式写 `AsQueryable`**：`var q = db.Devices;` 会把类型推断成 `DbSet<Device>`，后续 `q = q.Take(n)` 返回的是 `IQueryable<Device>`，类型对不上直接编译失败。显式声明 `IQueryable<Device>` 或先 `AsQueryable()` 都能解决，后者只是省一行声明。
- **执行时机**：`Take`、`Where` 只是把条件编进表达式树，数据库这边什么都没发生，也没有任何「缓存的结果」；真正的翻译与执行发生在 `ToList`（或 `First`、`Count` 等终点操作）那一刻。
- **代价对照**：`db.Devices.Take(5).ToList()` 生成 `SELECT ... LIMIT 5`，只搬 5 行；`db.Devices.ToList().Take(5)` 生成不带 LIMIT 的全表查询，把整表搬进内存再丢。结果一样，成本差数量级——3 行数据时看不出，十万行时是内存事故。

---

## 011　告警领域的三条待定（先登记，W3 再答）

**状态：未决。** 定为 W3（DTO 与统一返回落地之后）逐条填，填完把「状态」改成「已定」并补上理由。

**为什么现在不答**：这三条决定表结构（要不要状态字段、计数字段、时间窗字段），表结构决定接口长什么样。现在 POST 还是 Entity 直收、DTO 未落地，此时设计状态机，改表时得全推翻。顺序是死的：**先过门槛（DTO / 统一返回 / 异常不裸奔），再谈领域规则。**

**背景约束（先记住，别再论证）**：「能查、能写、能校验」是 CRUD 最低线，只算门槛，不算验收。验收藏在 `docs/CAREER.md` 决策二的「两层」。

### 011-A　告警怎么判（阈值之外还要什么）

- 待答：单次超阈值就报，还是「连续 N 次 / 持续 X 秒」才报？
- 待答：迟滞要不要做——触发阈值与恢复阈值是否分开（如 80℃ 触发、75℃ 恢复）？
- 待答并写理由：为什么是 30 秒不是 5 秒，为什么恢复阈值比触发低 5 度。

### 011-B　重复的怎么合并（同设备同规则反复触发）

- 待答：时间窗多长，滑动窗口还是固定窗口？
- 待答：窗口内多次触发是入库 200 条，还是合成 1 条并累计次数？
- 待答：值在阈值上下抖动（flapping）算什么——200 次独立告警，还是 1 条「不稳定」？

### 011-C　压下去之后怎么恢复（抑制与状态）

- 待答：维护窗口期内不报警，但「被抑制了多少条」记在哪？
- 待答：上游（网关 / 交换机）故障时，下游的连带告警要不要压制？判据是什么？
- 待答：连续 N 次采样正常才算恢复，N 取几？一次正常就恢复会有什么后果？
- 待答：告警有哪几个状态（触发 / 已确认 / 已恢复 / 已抑制），怎么流转。

> 参照物：Zabbix trigger 的 `count`/`for`、Prometheus Alertmanager 的 inhibition / grouping / flap detection。**是我们自己想清楚后拿来对答案的，不是照着抄的。**

---

## 012　POST 的入参契约（DTO 的四条硬规矩）

**背景**：11-28 第一版 DTO 让 `Id` 也进了 DTO，等于把主键交给前端；同时 `Name` 没有非空约束、`201 Created` 给了个点进去是 404 的 Location。四条一起定下来。

### 012-A　DTO 里不许有 `Id`

- **决策**：`DeviceDto` 只有 `Name`、`IpAddress` 两个字段。
- **理由**：`Id` 是数据库维护的内部状态，客户端说了不算。DTO 带 `Id` 等于允许前端指定主键：传一个已存在的 id 就撞 UNIQUE，抛 `DbUpdateException`，业务层那个 `catch (ArgumentException)` 接不住，直接 500。
- **落地**：`new Device(0, dto.Name, dto.IpAddress)`。EF 对自增主键有约定——**0 表示"尚未分配"**，`SaveChanges()` 之后 `validDevice.Id` 会被回填成真实值。

### 012-B　DTO 的字符串属性必须有默认值

- **决策**：`public string Name { get; set; } = string.Empty;`，`IpAddress` 同理。
- **理由**：`Nullable` 已开启，可空引用类型要求非空属性在构造时就有值，否则报 `CS8618`。给默认值不是"为了消警告"，是让"前端没传字段"这种情况落成一个**明确空串**，而不是一个不确定的 null 一路往下传。
- **配套**：真正的非空判断在 `Device` 构造函数里（`IsNullOrWhiteSpace`），DTO 只负责"接住"，不负责"验收"。

### 012-C　`201 Created` 的 Location 必须真能打开

- **决策**：既然 POST 返回 `Results.Created($"/api/devices/{id}", ...)`，就必须同时存在 `GET /api/devices/{id}`。
- **理由**：Location 是给客户端的**承诺**："新建的东西在这"。没有对应接口，这个头就是空头支票，前端照着跳就是 404。
- **不要为了省事把 `Created` 换成 `Ok`**：那是在删掉一个正确的 REST 语义去迁就一个没写的接口。正确方向是补接口，不是降标准。

### 012-D　Minimal API 不用 `[FromBody]`

- **决策**：参数直接写 `DeviceDto dto`，不加 `[FromBody]`，也不 `using Microsoft.AspNetCore.Mvc;`。
- **理由**：Minimal API 的绑定规则是"复杂类型默认从 Body 取，简单类型默认从路由/查询串取"。`DeviceDto` 是类，框架自己知道去 JSON 里找；`[FromBody]` 是 MVC 时代 Controller 的写法，搬过来只是噪音。
- **留下的口子**：`SaveChanges()` 抛的 `DbUpdateException` 目前仍然漏成 500，本地 try-catch 只接 `ArgumentException`。**这一条刻意不修**，交给 W2 的全局异常中间件统一兜底——每个接口各写一遍 try-catch 是把错误处理散成二十份。

---

## 待验证的问题

- [ ] 停掉正在跑的服务再编译，是否每次都能解决 MSB3027？（目前只验证过 1 次）
- [ ] `git restore` 能不能救回**未提交**的新文件？（预期：不能，需要 `git clean` 或从别处恢复）
- [x] **007 与代码不一致**（2026-11-25 已关闭）：代码已改为 `take.Value <= 0` 返 400，与 007 对齐。
