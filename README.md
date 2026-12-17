# Motty Hosts for OpenDeck

English | [简体中文](README.zh-CN.md)

A Windows plugin for [OpenDeck](https://github.com/nekename/OpenDeck) that opens a saved, authorized Motty SSH host using the desktop HTTP MCP `terminal_open` tool. Each key stores only the Motty host ID, not the host address or password. A separate **Open Local Terminal** action opens Motty's default local shell through its command line.

## Features

- Select an MCP-authorized Motty SSH host per key and request a terminal connection.
- Open Motty's default local shell with a separate action, without configuring MCP.
- Store the shared MCP token in Windows Credential Manager rather than key settings.
- Follow OpenDeck's English or Simplified Chinese language setting.

## Requirements

- Windows 10 or 11, OpenDeck, and a supported device.
- .NET 10 Windows Desktop Runtime x64 for the framework-dependent build below, and the .NET 10 SDK to build from source.
- Motty with desktop HTTP MCP support for `list_hosts` and `terminal_open`. The local terminal action requires a Motty version supporting `--local-shell` and `--reuse-window`.
- Node.js is needed only for the tests.

## Download and install

1. Download `motty-deck-win-x64.zip` from [GitHub Releases](https://github.com/CmcnPro/opendeck-motty/releases). The Windows x64 build is self-contained and does not require a separate .NET installation.
2. Completely exit OpenDeck, including the system tray. Extract the archive and copy the enclosed `com.local.motty.sdPlugin` folder into `%APPDATA%\opendeck\plugins\`. For updates, back up any files you want to keep in the old plugin folder, then replace it with the extracted folder.
3. Restart OpenDeck and add the desired action to a key. Existing key settings are stored by OpenDeck, not in the plugin folder.

## Build and install from source

Run these commands in this plugin's directory in PowerShell:

```powershell
dotnet publish .\src\MottyDeck.csproj -c Release -r win-x64 --self-contained false -o .\plugin\com.local.motty.sdPlugin
powershell -ExecutionPolicy Bypass -File .\install.ps1
```

The installer copies the plugin to `%APPDATA%\opendeck\plugins\com.local.motty.sdPlugin` and will not overwrite an existing installation. Completely exit and restart OpenDeck.

To update an existing installation, rebuild, completely exit OpenDeck, and run `powershell -ExecutionPolicy Bypass -File .\update.ps1`; then restart OpenDeck. The update preserves existing logs and Windows credentials.

## Connect to a saved SSH host

1. Keep Motty running. Under its MCP settings, enable the Motty session over HTTP and ensure the access level is not read-only. Motty's ask mode may require approval for each request; enabling unrestricted access merely to avoid prompts is not recommended.
2. In the desired SSH host's advanced settings, allow MCP agent connections.
3. In OpenDeck, drag **Motty → Connect to Saved Host** onto a key. Expand the connection settings, copy the **HTTP address and access token** from Motty's MCP settings, and save them. These settings are shared by all keys using this plugin.
4. Select **Refresh hosts** and choose a host from the list. Different keys can select different hosts.
5. Press the key and approve the request in Motty if prompted; complete any host fingerprint, password, or verification-code prompts. The success indicator means Motty accepted the open request, not that SSH login succeeded.

If a host is missing, check that it is a regular SSH host and is authorized for MCP, then refresh the list. For connection failures, check the token, MCP address, and access level. Keep the HTTP service enabled after restarting Motty. Opening Telnet, RDP, or other non-SSH hosts through this interface is not supported.

## Open a local terminal

Drag **Motty → Open Local Terminal** onto a key. It opens Motty's default local shell, preferring to reuse an existing window, and does not require MCP configuration. The plugin launches `%LOCALAPPDATA%\Programs\Motty\motty.exe`. A success indicator means the launch request was sent, not that the shell has completed startup.

## Security

The token is stored in the current Windows user's Credential Manager as `OpenDeck-Motty-MCP`, not in key settings or the plugin log. It is a general Motty HTTP service token, **not limited to these two tools**; its permissions depend on Motty's MCP access level. Do not share it, and consider which local software you trust. The plugin sends the token only to `http://127.0.0.1:port/mcp` and does not automatically follow redirects. Save the new token in the plugin after resetting it in Motty. You can remove it using Windows Credential Manager.

## Language

The plugin supports English and Simplified Chinese, following OpenDeck's language setting. Other languages fall back to English. Reopen the action settings after changing the language; restart OpenDeck if necessary. Host names and error details returned by Motty itself are not translated by the plugin.

## Tested environment

The following local environment was used for the non-disruptive localization test; it is an example of what was tested, not a complete compatibility list:

| Component | Environment |
| --- | --- |
| OS | Windows 11 Pro x64, build 26300.10251 |
| .NET SDK | 10.0.203 |
| .NET Windows Desktop Runtime | 10.0.7 and 10.0.16 installed |
| Node.js | 26.12.1 |
| OpenDeck | 2.14.3 installed; the localization test uses a mock host |
| Motty | 0.4.89 installed; the localization test does not connect to it |
| Device | Mirabox M18 is a target device; physical-device behavior was not verified by this test |

The mock localization test passed for Chinese and English backend error messages. It does not verify an actual Motty MCP connection, SSH login, or local-terminal launch. The protocol and live diagnostics below are separate tests and were not run as part of this non-disruptive check.

## Development and tests

After publishing, run:

```powershell
node .\tests\i18n.cjs
node .\tests\protocol.cjs
node .\tests\check-live.cjs
```

`i18n.cjs` checks English and Chinese backend error messages with a mock OpenDeck connection. `protocol.cjs` uses mock OpenDeck and MCP servers and creates and removes an isolated test credential; **its local terminal test actually launches Motty and opens a local terminal**. `check-live.cjs` reads the local Motty configuration and sends HTTP MCP requests to check the real service interface and authorized-host count; it does not print tokens or host information or establish an SSH connection. The plugin does not directly read the Motty database.

## Publishing a release

Push a version tag (for example, `git tag v1.2.0` followed by `git push origin v1.2.0`) to build a self-contained Windows x64 ZIP and publish it as a GitHub Release. Tags containing `-` are marked as prereleases. Update the manifest version before tagging.

## License

This project is licensed under the [GNU Affero General Public License v3.0 only](LICENSE) (AGPL-3.0-only).
