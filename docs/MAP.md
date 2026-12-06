# 项目地图

> 隔天回来先看这一页。
> 这里只记「现在是什么、下一步做什么」。排期看飞书周表，长期判断看 CAREER.md，执行流程看 REVIEW.md。

---

## 一、现在到哪（2026-12-04）

- AlarmApi：.NET 9 + EF Core 9 + SQLite，端口 5131。
- 已通：`GET /api/devices`（take 边界、`OrderBy(Id)`）、`GET /api/devices/{id}`、`POST /api/devices`（DTO、校验、201）。
- 结构：`Controllers/` + `Services/` + `Exceptions/` + `Entities/` + `Dtos/` + `Common/ApiResult.cs` + `Middleware/GlobalExceptionMiddleware.cs`。
- 分层定型：Controller / Service 两层，不建空 Repository；`AlarmDbContext` 暂时仍在全局命名空间。
- 返回体：设备接口统一 `{code, message, data}`；成功 `code=0`，失败 `code` 与 HTTP 状态码同值；`/api/health` 保持原样。
- 异常分工：Service 与实体抛出业务异常，全局中间件统一翻译；`BadRequestException → 400`、`DuplicateIpException → 409`、未知异常 → 500。
- 日志：4xx 记 Warning；5xx 用 `LogError(ex, ...)` 保留堆栈。
- 数据：4 台 Device；50 万条 Alarm；`Devices.IpAddress` 有唯一索引，`Alarms.DeviceId` 有索引。
- 已归档：分层、409 两分支、统一返回体、400/404/500 与日志证据在 `docs/evidence/05-分层与异常/`。
- 最近修复：实体校验从 `ArgumentException` 改为 `BadRequestException`，避免非法 IP 被误翻成 500（commit `261d459`）。
- 文件级骨架、每个文件属于哪一层、改它会影响谁：看 `ARCH.md`。

### 当前还欠什么

- W2 只剩 DI 生命周期实证：Scoped / Singleton / Transient 的对象边界，以及 Singleton DbContext 的并发风险。
- 告警数据已经存在，但还没有正式的告警查询接口；这是下一步的业务主线。
- 周末维护另行安排：`net10.0` 升级、EF Core 10、`SQLitePCLRaw` 版本处理。不和功能开发混在一次提交里。

---

## 二、下一件：让已有知识落到真实数据上

### 2026-12-05（周六）：告警历史查询第一版 + 最小回归脚本

只做一个业务接口：

`GET /api/alarms?deviceId=1&pageSize=20&lastId=<上一页最后一条Id>`

第一版约束：

- 用现有 50 万条 Alarm，不造几千台假 Device。
- 按 `DeviceId` 筛选，按 `Id` 倒序，用 `lastId` 做 keyset 分页。
- `pageSize` 默认 20、最大 100；非法参数返回 400。
- 返回 DTO，不额外引入告警状态机、阈值合并、JWT、异步化。
- `Id` 倒序只代表插入先后；业务上的按时间倒序留给下一版，不假装两者永远相同。

同时把现有设备接口的验收请求整理为 `tools/smoke.ps1`：启动服务、检查状态码和关键 message、停止服务。先不引入 xUnit。

**验收**：

1. 连续取两页，Id 不重复、不漏接，第二页 SQL 有 `Id < lastId` 条件和明确排序。
2. `deviceId <= 0`、`pageSize <= 0`、`pageSize > 100` 都返回 400。
3. 老接口仍能过：正常列表、详情 200/404、坏 IP 400、重复 IP 409、health 200。
4. 先写预测再跑；截图自己拍，脚本负责以后重复防回归。

### W3 继续

在真实告警查询上补 DTO、筛选与分页契约，不从四条 Device 数据上凭空练分页。告警怎么判、怎么合并、怎么恢复仍属后续规则设计，不和查询接口一起做。

---

## 三、分层边界：保留这两条判断

- `take <= 0`、IP 格式不合法：是调用方输入问题，抛 `BadRequestException`，中间件翻成 400。
- IP 已存在：是业务规则冲突，Service 抛 `DuplicateIpException`，中间件翻成 409。
- 数据库异常只在 Service 翻译成业务异常；Controller 不认识 Sqlite，也不重复写 try-catch。
- 什么时候才加 Repository：同一份查询多处复用，或确实要换数据源。现在不满足。

---

## 四、文档只保留四个活入口

| 要查什么 | 看哪里 | 更新时机 |
|---|---|---|
| 这周做什么 | 飞书《C#后端学习计划表》 | 每周复盘、计划确实变化时 |
| 项目现在是什么 | 本文件 | 每周一次，或结构发生明显变化时 |
| 为什么这么选 | `DECISIONS.md` | 做出决定时 |
| 下次怎么避免再踩 | `PITFALLS.md` | 踩坑并验证原因后 |

`CAREER.md` 只管长期方向；`REVIEW.md` 只管执行流程；`LAYERS.md` 是 W2 学习笔记，不再承担当前进度。

长篇问答不整份搬进主文档，只提炼以后忘了会出事的判断。过期进度直接改，不保留一堆“待做”的假话。

---

## 五、自查：怎么知道真会了

标准只有一个：**能不能预测。**

1. 这个概念，我举得出一个反例吗？
2. 给个没见过的输入，我猜的输出跟实际一样吗？
3. 改这一行，哪几处跟着变？老功能怎么证明没坏？

AI 可以代做机械替换，但**预测结果、选择方案、验收证据**不能外包。

*建立于 2026-12-01；2026-12-04 清理过期进度。*
