# 分层笔记（W2）

> 2026-12-02 那天问了一整天的东西，按「会不会」重新排了一遍。
> 不按时间线，按「你现在能拿它干什么」排。

---

## 一、今天真正拿下的

下面五条，能不看资料讲出来，就算过。

| 概念 | 一句话讲清 | 怎么验 |
|---|---|---|
| DI | 你不用 `new`，框架按构造函数要什么就递什么 | 把 `AddScoped` 那行删掉，看它报什么错 |
| 为什么不能自己 `new DbContext` | 拿不到连接串；而且每次 new 会漏连接 | 纸上推演就够 |
| 为什么要包自定义异常 | Controller 不该认识 Sqlite；包里存的是「业务含义」 | 看 Controller 的 catch 里有没有 Sqlite 字样 |
| `CreatedAtAction` | 让框架按路由表生成 Location，不手抄 URL | 把路由前缀改一下，看 Location 跟不跟着变 |
| 换库的影响面 | 改 `UseSqlite` + 改 Service 里的错误码 | 推演一遍，不用真换 |

---

## 二、三条还没验的

**1.「Controller 里不许出现 `db.`」**

这条你今天没验过。在 IDE 里搜 `Controllers/` 目录下的 `db.`，零结果才算成立。

**2.「换库只改两处」**

推演一下：把 `UseSqlite("Data Source=alarm.db")` 想象成 `UseMySql(...)`。

然后问：`DeviceService` 里的 `SqliteException`、`SqliteErrorCode: 19` 怎么办？

那里也要改。所以是两处，不是一处——**这正是分层的账单：数据库方言被关在 Service 里，但没消失。**

**3.「请求流水线」**

今天的日志能看到 `SELECT` / `INSERT`，但看不到 Controller 和 Service 之间的跳转。

这条要等 W5 上 Serilog 之后才真能验。

---

## 三、问了三遍的两个卡点

### 卡点一：`[FromBody]` 到底加不加

**答案：删。**

- Minimal API 和 Controller，复杂类型都默认从 body 读。
- 只有「简单类型要从 body 读」才必须写。

「正规军」「显式声明意图」都是习惯，不是规则。

判断标准一句话：**写和不写，行为一样，就不写。**

那个「自动挡换挡、老司机看仪表盘」的比喻是错的——看仪表盘不改变车，写特性也不改变绑定。

### 卡点二：`CreatedAtAction` 为什么能看别的方法的特性

看着诡异。换个问法就通了：

**Location 头里的地址，定义权在谁手上？**

在路由系统手上。

你手写 `$"/api/devices/{id}"`，等于把路由规则抄了一份进代码。抄的那份**不会自动更新**——路由一改它就过期，而且不报错，客户端点进去 404。

`CreatedAtAction` 做的事是：不抄，直接问路由系统「这个 Action 的地址长什么样」。

所以它不是「偷看别的方法的隐私」，是「向唯一的权威要一份实时地址」。

### 卡点三：你的 `Take` 没有 `OrderBy`

这条你没问，但 EF 自己报了警告：

```
warn: Microsoft.EntityFrameworkCore.Query[10102]
The query uses a row limiting operator ('Skip'/'Take') without an 'OrderBy' operator.
```

不排序的分页，返回哪几条是不确定的。现在数据少，看着稳定。

修法：`OrderBy(d => d.Id)` 放在 `Take` 前面（SQL 里 ORDER BY 也在 LIMIT 前面）。

面试问「分页为什么一定要排序」，这就是标准答案。

---

## 四、一条给以后的提醒

今天那个 AI 说你的代码「极其完美」「拿满分」。

**「完美」这个词，以后别信。**

它漏了 `OrderBy` 那条警告，漏了种子数据还在自己发号，也没管 `num < 0` 那个永远不成立的判断。

不是说它坏。是说：**AI 读得懂你的代码，但看不到你的运行时。** 警告、日志、异常，只有你自己跑才出现。

所以「完美」这种话，只能由测试结果说，不能由谁的评价说。

---

## 五、下一步

W2 剩两件：

1. `GetDevices` 加 `OrderBy`
2. 模型从 `Program.cs` 挪到 `Models/`（顺手给 `DeviceDto` 单独一个文件）

然后进 W3：DTO 落地、分页筛选。

---

*2026-12-03*
