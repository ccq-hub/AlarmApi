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

---

## 待验证的问题

- [ ] 停掉正在跑的服务再编译，是否每次都能解决 MSB3027？（目前只验证过 1 次）
- [ ] `git restore` 能不能救回**未提交**的新文件？（预期：不能，需要 `git clean` 或从别处恢复）
