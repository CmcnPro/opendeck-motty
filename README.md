# Motty 主机：OpenDeck 插件

在 Windows 上从 Motty 已授权的 SSH 主机中选择一台，按键时调用桌面 HTTP MCP 的 `terminal_open`。每个按键仅保存 Motty 主机 ID，不复制主机地址或密码。

## 安装

需要 Windows 10/11、.NET 10 桌面运行时、OpenDeck、支持桌面 HTTP `list_hosts` 和 `terminal_open` 的 Motty。

在 PowerShell 中运行 `./install.ps1`，然后**完全退出并重启 OpenDeck**。如插件目录已存在，安装脚本不会覆盖，请先备份原目录。

## 使用

1. 保持 Motty 运行，在设置 → MCP 中开启「使用 Motty 会话（HTTP）」；确认访问级别不是「仅观察」。Motty 的「询问」模式可能要求每次在 Motty 中批准；不建议为免确认而开启允许所有操作。
2. 在目标 SSH 主机的高级设置里允许 MCP 代理连接。
3. 在 OpenDeck 中将「Motty → 连接已保存主机」拖到按键上。展开连接设置，从 Motty 的 MCP 设置中复制 **HTTP 地址和访问令牌**，填入并保存。这是所有此插件按键共用的设置。
4. 点击「刷新主机列表」，在下拉框选取主机。其他按键可分别选择不同的主机。
5. 按键后按需在 Motty 中批准，完成主机指纹、密码或验证码提示。按键的成功提示仅表示 Motty 已接受打开请求，不代表 SSH 登录成功。

令牌保存于当前 Windows 用户的凭据管理器（`OpenDeck-Motty-MCP`），不写入按键配置或插件日志。此令牌是 Motty HTTP 服务的通用访问令牌，权限取决于 Motty 的 MCP 访问级别，**并非只允许这两个工具**；不要与他人共享，并留意本机软件的信任情况。插件仅允许将令牌发往 `http://127.0.0.1:端口/mcp`，不会自动跟随重定向。重置 Motty 令牌后需重新保存。可在 Windows 凭据管理器中删除该凭据。

如果主机不显示，检查是否为普通 SSH、是否已授权 MCP，然后刷新；如果连接失败，检查令牌、MCP 地址和访问级别。Motty 重启后需保持 HTTP 服务启用。当前插件不支持通过该接口打开 Telnet、RDP 等非 SSH 主机。

## 开发与验证

```powershell
dotnet publish src/MottyDeck.csproj -c Release -r win-x64 --self-contained false -o plugin/com.local.motty.sdPlugin
node tests/protocol.cjs
node tests/check-live.cjs
```

`protocol.cjs` 使用模拟的 OpenDeck 和 MCP 服务，仅创建隔离测试凭据并清除；`check-live.cjs` 只读本机 Motty 配置来验证真实服务的接口和已授权主机数量，不打印令牌或主机信息，也不建立 SSH 连接。插件不直接读取 Motty 数据库。
