# Motty 主机：OpenDeck 插件

[English](README.md) | 简体中文

在 Windows 上从 Motty 已授权的 SSH 主机中选择一台，按键时调用桌面 HTTP MCP 的 `terminal_open`。每个按键仅保存 Motty 主机 ID，不复制主机地址或密码。也可使用独立的「打开本地终端」动作，通过 Motty 命令行打开默认本地 Shell。

## 功能

- 为每个按键选择一台已授权 MCP 的 Motty SSH 主机，请求打开终端连接。
- 使用独立动作打开 Motty 默认本地 Shell，无需配置 MCP。
- 将共用的 MCP 令牌保存在 Windows 凭据管理器，而非按键配置中。
- 跟随 OpenDeck 的 English 或简体中文语言设置。

## 下载与安装

1. 从 [GitHub Releases](https://github.com/CmcnPro/opendeck-motty/releases) 下载 `motty-deck-win-x64.zip`。Windows x64 版本为自包含构建，无需另行安装 .NET。
2. 完全退出 OpenDeck（包括系统托盘），解压后将其中的 `com.local.motty.sdPlugin` 文件夹复制到 `%APPDATA%\opendeck\plugins\`。更新时先备份旧插件目录中需要保留的文件，再用解压出的文件夹替换旧目录。
3. 重新启动 OpenDeck，将需要的动作添加到按键。按键设置由 OpenDeck 保存，不在插件目录中。

## 安装

需要 Windows 10/11、.NET 10 桌面运行时、OpenDeck、支持桌面 HTTP `list_hosts` 和 `terminal_open` 的 Motty。

在本插件目录的 PowerShell 中先执行 `dotnet publish .\src\MottyDeck.csproj -c Release -r win-x64 --self-contained false -o .\plugin\com.local.motty.sdPlugin`，再运行 `powershell -ExecutionPolicy Bypass -File .\install.ps1`，然后**完全退出并重启 OpenDeck**。如插件目录已存在，安装脚本不会覆盖；更新时请重新发布并先退出 OpenDeck，再运行 `powershell -ExecutionPolicy Bypass -File .\update.ps1`。更新不会删除既有日志或 Windows 凭据。

## 使用

1. 保持 Motty 运行，在设置 → MCP 中开启「使用 Motty 会话（HTTP）」；确认访问级别不是「仅观察」。Motty 的「询问」模式可能要求每次在 Motty 中批准；不建议为免确认而开启允许所有操作。
2. 在目标 SSH 主机的高级设置里允许 MCP 代理连接。
3. 在 OpenDeck 中将「Motty → 连接已保存主机」拖到按键上。展开连接设置，从 Motty 的 MCP 设置中复制 **HTTP 地址和访问令牌**，填入并保存。这是所有此插件按键共用的设置。
4. 点击「刷新主机列表」，在下拉框选取主机。其他按键可分别选择不同的主机。
5. 按键后按需在 Motty 中批准，完成主机指纹、密码或验证码提示。按键的成功提示仅表示 Motty 已接受打开请求，不代表 SSH 登录成功。

如需打开本地终端，将「Motty → 打开本地终端」拖到另一个按键。它使用 Motty 的默认本地 Shell，优先复用现有窗口，不需要配置 MCP。插件从 `%LOCALAPPDATA%\Programs\Motty\motty.exe` 启动 Motty；需要支持 `--local-shell` 和 `--reuse-window` 的 Motty 版本。成功提示仅表示启动请求已发出。

令牌保存于当前 Windows 用户的凭据管理器（`OpenDeck-Motty-MCP`），不写入按键配置或插件日志。此令牌是 Motty HTTP 服务的通用访问令牌，权限取决于 Motty 的 MCP 访问级别，**并非只允许这两个工具**；不要与他人共享，并留意本机软件的信任情况。插件仅允许将令牌发往 `http://127.0.0.1:端口/mcp`，不会自动跟随重定向。重置 Motty 令牌后需重新保存。可在 Windows 凭据管理器中删除该凭据。

如果主机不显示，检查是否为普通 SSH、是否已授权 MCP，然后刷新；如果连接失败，检查令牌、MCP 地址和访问级别。Motty 重启后需保持 HTTP 服务启用。当前插件不支持通过该接口打开 Telnet、RDP 等非 SSH 主机。

## 语言

插件跟随 OpenDeck 的语言设置，支持 English 和简体中文；其他语言回退到 English。切换语言后重新打开动作设置，必要时重启 OpenDeck。Motty 返回的主机名和错误详情由 Motty 决定，插件不会翻译。

## 已测试环境

以下是本机非干扰式本地化测试使用的环境，并非完整兼容性列表：

| 项目 | 环境 |
| --- | --- |
| 操作系统 | Windows 11 Pro x64，构建号 26300.10251 |
| .NET SDK | 10.0.203 |
| .NET Windows Desktop Runtime | 已安装 10.0.7 和 10.0.16 |
| Node.js | 26.12.1 |
| OpenDeck | 已安装 2.14.3；本地化测试使用模拟宿主 |
| Motty | 已安装 0.4.89；本地化测试不会连接 Motty |
| 设备 | Mirabox M18 是目标设备；此测试未验证实体设备 |

模拟本地化测试已通过中英文后端错误消息检查，但不验证实际 Motty MCP 连接、SSH 登录或本地终端启动。下面的协议测试和真实服务诊断是独立测试，未包含在此次非干扰式检查中。

## 开发与验证

```powershell
dotnet publish src/MottyDeck.csproj -c Release -r win-x64 --self-contained false -o plugin/com.local.motty.sdPlugin
node tests/i18n.cjs
node tests/protocol.cjs
node tests/check-live.cjs
```

`i18n.cjs` 使用模拟的 OpenDeck 连接检查中英文后端错误消息。`protocol.cjs` 使用模拟的 OpenDeck 和 MCP 服务，仅创建隔离测试凭据并清除；其中本地终端测试会真实启动 Motty 并打开一个本地终端；`check-live.cjs` 读取本机 Motty 配置并发送 HTTP MCP 请求，以验证真实服务的接口和已授权主机数量，不打印令牌或主机信息，也不建立 SSH 连接。插件不直接读取 Motty 数据库。

## 发布新版本

推送版本标签（例如依次执行 `git tag v1.2.0` 和 `git push origin v1.2.0`）后，GitHub Actions 会构建自包含的 Windows x64 ZIP 并发布 GitHub Release。包含 `-` 的标签会标记为预发布。打标签前请更新 manifest 版本号。

## 许可证

本项目采用 [GNU Affero General Public License v3.0 only](LICENSE)（AGPL-3.0-only）许可证。
