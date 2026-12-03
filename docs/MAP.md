# 项目地图

> 隔天回来先看这一页。
> 这里管「东西在哪」。排期看周表，判断看 CAREER.md，执行流程看 REVIEW.md。

---

## 一、现在到哪（2026-12-03）

- AlarmApi：.NET 9 + EF Core 9 + SQLite，端口 5131。
- 已通：`GET /api/devices`（take 边界、`OrderBy(Id)`）、`GET /api/devices/{id}`、`POST`（DTO + 校验 + 201），全部走 `Controllers/DevicesController.cs`。
- 结构：`Controllers/` + `Services/DeviceService.cs` + `Exceptions/` + `Entities/`（Device、Alarm、DeviceStat）+ `Dtos/` + `Common/ApiResult.cs` + `Middleware/GlobalExceptionMiddleware.cs`；`Program.cs` 只剩装配、健康检查、种子。
- 返回体：所有设备接口统一 `{code, message, data}`；成功 `code=0`，失败 `code` 与 HTTP 状态码同值；`/api/health` 未套外壳（无业务，保留原样）。
- 已改掉：路由写死 `[Route("api/devices")]`、Service 里的 HttpResults 依赖、Controller 里重复的 try-catch。
- 待办两处：`AlarmDbContext` 仍在全局命名空间；`net9.0` 已过支持期，待升 `net10.0` + EF Core 10（单独一次，不夹在日常里）。
- 下一件：W3 分页（keyset 分页替换 OFFSET），见周表。
- 库：`IX_Devices_IpAddress` 唯一索引在库里；409 两条分支均已实测，证据在 `docs/evidence/05-分层与异常/`。

---

## 二、分层：现在拆两层，不拆三层

三层里那个 Repository 在 EF Core 上基本是重复的——`DbContext` 本身就是 Repository + UnitOfWork。现在硬拆，Service 全是转手，Repository 全是 `db.Devices`，三层变三个转发。

**CAREER.md 第 4 节自己也写着：不为了凑够三层硬塞空 Repository。**

| 现在（全在 Program.cs） | 拆完去哪 | 为什么 |
|---|---|---|
| `CreateBuilder` / `AddDbContext` / `AddOpenApi` | Program.cs 不动 | 组装 |
| `CreateScope` + `EnsureCreated` + 种子 | Program.cs，或单独的 `DbInitializer` | 启动期一次性 |
| `/api/health` | 留在 Program.cs | 没有业务 |
| `GET /api/devices`（take 校验） | Controller 收参数 → Service 查 | — |
| `GET /api/devices/{id}` | 同上 | — |
| `POST`（DTO + try/catch） | Controller 转 DTO → Service 建实体 → 201 | — |
| `DeviceDto` | `Dtos/DeviceDto.cs` | 现在堆在 Program.cs 底部 |
| `Device` | `Entities/Device.cs` | 同上（MAP 原写 Models/，按 DECISIONS 016 统一叫 Entities/） |

**已落地（12-02）**：`Controllers/DevicesController.cs`、`Services/DeviceService.cs`、`Exceptions/DuplicateIpException.cs` 三个文件已建；`Program.cs` 里的三个 `Map*` 已删。剩下的活是把四个类型搬出 Program.cs 并加命名空间。

### 一条分界判断（比目录结构有用）

`take <= 0` 返 400 —— 归 **Controller**。它判的是「请求合不合法」。

「这个 IP 已经存在」返 409 —— 归 **Service**。它判的是「业务规则」。

**什么时候加 Repository**：出现「同一份查询三个地方用」，或者要换数据源的时候。现在一个都没有。

---

## 三、笔记在哪（按要做的事查，别按章号）

章号是乱的：笔记（二）是「第三章」，W2 又从「第一章」重开。按章号找必然找不到。

| 要做的事 | 翻哪 |
|---|---|
| 改接口、参数、状态码 | 笔记① 第一、二章 |
| EF Core、DbContext、种子、EnsureCreated | 笔记（二）第三章 |
| POST、DTO、谁发号、编码 | 笔记（二）第四章 |
| 建表、约束、外键 | W2 第一～四章 |
| 唯一索引、异常链（19 与 2067） | W2 第五章 |
| 多表查询、执行计划、批量写入 | W2 第七～十章 |

**不用「有空就翻」。** 用的时候按这张表查，比通读省一半时间。

---

## 四、自查：怎么知道真会了

标准只有一个：**能不能预测。**

- 能讲出来 → 只证明记得
- 给个没见过的输入，先说结果再跑 → 证明真懂
- 改一处，说得出哪几处跟着变 → 证明掌握

三个问题：

1. 这个概念，我举得出一个反例吗？（举不出，就是只知道正面）
2. 这个输入，我猜的输出跟实际一样吗？
3. 改这一行，哪几处跟着变？

### 学到的内容分两类

判据一句：**忘了会出事的写下来；忘了查一下就行的，不查。**

| 类型 | 例子 | 怎么处理 |
|---|---|---|
| 判断类 | DTO 为什么不能有 Id、19 为什么收到 2067、前导零为什么拦 | 写进 DECISIONS，忘了翻「理由」那一段 |
| 操作类 | `AddScoped` 怎么写、`PRAGMA` 怎么敲、`dotnet ef` 命令 | 不用背，忘了就查 |

笔记里的表格、口诀、编号，是脚手架，不是知识本身。用完就拆。

---

*建立于 2026-12-01。*
