# AlarmApi

一个用 ASP.NET Core Web API 写的告警管理后台，个人学习项目：设备管理 + 告警查询，按 Controller / Service / DTO 三层拆分，统一异常返回体，带一组冒烟回归脚本。

## 技术栈

- .NET 9 / ASP.NET Core Web API
- Entity Framework Core 9 + SQLite
- Scalar.AspNetCore（开发环境下的接口文档页）

## 功能

- 设备：`GET/POST/PUT/DELETE /api/devices`
  - 新增/修改时校验 IP 格式（段数、字符集、前导零、越界）
  - 应用层查重 + 数据库唯一索引，重复 IP 返回 409
  - 设备下还有告警时禁止删除，返回 409
- 告警：`GET /api/alarms`
  - 支持 `deviceId` 筛选，`beforeId` + `take` 的 keyset 分页，返回 `hasMore`
  - 参数不合法返回 400
- 统一返回体 `{ code, message, data }`，全局异常中间件把业务异常翻译成 400 / 404 / 409，未知异常返回 500
- 健康检查：`GET /api/health`

## 运行

```powershell
cd C:\Users\陈川琦\source\repos\AlarmApi
dotnet run
```

- 默认监听 `http://localhost:5131`
- 启动时自动建库（`alarm.db`，已被 `.gitignore` 忽略）并写入几条种子设备与告警
- 开发环境接口文档：`/scalar/v1`

## 回归脚本

```powershell
powershell -ExecutionPolicy Bypass -File tools/smoke.ps1
```

共 19 个检查点，覆盖正常返回、参数校验、重复 IP、设备有告警时的删除限制等；失败时退出码非 0。

## 目录

```
Controllers/   路由层：接参数、调 Service、包 ApiResult
Services/      业务层：参数校验、查重、分页
Dtos/          入参/出参形状
Entities/      数据库实体
Middleware/    全局异常中间件
Exceptions/    业务异常类型
Common/        ApiResult 统一返回体
tools/         smoke.ps1 冒烟脚本
docs/          架构、决策、踩坑、实验记录
```

更多说明见 [docs/ARCH.md](docs/ARCH.md)。

## 说明

- 个人学习项目，未接认证/授权、未做部署。
- 仓库里 `Controllers/ProbeController.cs` 和 `LifecycleProbes.cs` 是验证 DI 生命周期的实验代码，不是业务接口。