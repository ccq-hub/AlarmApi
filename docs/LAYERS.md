# 分层笔记（W2）

> 这份只保留分层中容易再次判断错的内容，不记录当前进度。当前进度看 MAP.md。

## 一、已经落地并验过的

- **DI**：框架按构造函数递依赖。只看 `AddScoped` 能跑还不够，对象边界要用实例 Id 实测。
- **为什么不能随手 `new DbContext`**：不是一句“必然漏连接”，而是连接串、释放时机、并发边界都绕开了容器，责任全回到自己手里。
- **自定义异常**：它表达业务含义与责任归属，不让 Controller 或中间件认识 Sqlite。
- **`CreatedAtAction`**：Location 由路由系统生成，不手抄 URL；路由变了，它跟着变。
- **Controller 边界**：`Controllers/` 下没有 `db.`，也没有 Entity Framework 的 using。
- **Service 边界**：`Services/` 下没有 ASP.NET HTTP 返回类型；数据库异常在 Service 内翻译成业务异常。

## 二、统一返回以后，分工变了

旧笔记里“Controller 负责把异常翻译成状态码”已经过期。

现在是：

1. Controller 接参数、调用 Service、返回正常结果。
2. Service 与实体发现业务问题，抛出具体异常。
3. 全局中间件把异常统一翻译成 HTTP 状态码和 `ApiResult<T>`。
4. 4xx 记 Warning；5xx 记 Error 并保留堆栈。

所以 Controller 里不再重复 try-catch。**少了重复兜底，不代表没有处理，而是处理被集中了。**

## 三、两个容易误判的语法点

### `[FromBody]` 现在不用写

当前 Controller 有 `[ApiController]`，复杂 DTO 默认从 Body 绑定。写与不写行为一样，就不写。

### `CreatedAtAction` 不是偷看别的方法

它是在向路由系统要地址。Location 的定义权在路由表，不在手抄字符串里。

## 四、`Take` 与排序：已修，但还有下一层

`GetDevices` 已补 `OrderBy(d => d.Id)`，终端 SQL 已出现 `ORDER BY ... LIMIT`，EF 的 10102 警告消失。

但 `OrderBy + Skip/Take` 仍不能保证数据变动时分页不重复、不遗漏。下一步在 50 万条 Alarm 上做 keyset 分页，用“上一页最后一条的 Id”继续查，而不是只背这个结论。

## 五、换库的真实账单

把 SQLite 换成 MySQL，不只是改 `UseSqlite`。

`DeviceService` 里的 `SqliteException`、`SqliteErrorCode: 19` 也是数据库方言，同样需要改。分层是把方言关在一个较小的区域里，不是让方言凭空消失。

## 六、暂时没验透的

- Scoped / Singleton / Transient：同请求与跨请求分别是什么对象。
- Singleton DbContext：要用**同时未结束的两个数据库操作**验证风险；顺序发两次请求没报错，不等于安全。
- 请求内部的完整链路日志：现在能看到 SQL 和异常日志，Controller / Service 的跳转日志等后续可观测性阶段再补。

## 七、保留的一条提醒

“代码看起来完美”不算证据。警告、日志、异常和真实数据分布，只有跑起来才出现。

*2026-12-02 初写；2026-12-04 删除已完成事项与过期分工。*
