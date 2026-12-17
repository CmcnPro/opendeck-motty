using System.Collections.Concurrent;
using System.Diagnostics;
using System.Net;
using System.Net.Http.Headers;
using System.Net.WebSockets;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.Json;

internal static class Program
{
    const string Action = "com.local.motty.connect";
    const string LocalAction = "com.local.motty.local";
    static readonly ConcurrentDictionary<string, string> Actions = new();
    static readonly AsyncLocal<bool?> RequestChinese = new();
    static bool DefaultChinese;
    static bool IsChinese(string value) => value.Replace('-', '_').Equals("zh_CN", StringComparison.OrdinalIgnoreCase);
    static string Tr(string chinese, string english) => (RequestChinese.Value ?? DefaultChinese) ? chinese : english;
    static readonly ClientWebSocket Socket = new();
    static readonly SemaphoreSlim SendLock = new(1, 1);
    static readonly ConcurrentDictionary<string, string> Hosts = new();
    static readonly HttpClient Http = new(new HttpClientHandler { UseProxy = false, AllowAutoRedirect = false }) { Timeout = TimeSpan.FromMinutes(3) };
    static string Get(JsonElement e, string key) => e.ValueKind == JsonValueKind.Object && e.TryGetProperty(key, out var x) && x.ValueKind == JsonValueKind.String ? x.GetString() ?? "" : "";
    static JsonElement Prop(JsonElement e, string key) => e.ValueKind == JsonValueKind.Object && e.TryGetProperty(key, out var x) ? x : default;
    static async Task Send(object value) { var data = JsonSerializer.SerializeToUtf8Bytes(value); await SendLock.WaitAsync(); try { if (Socket.State == WebSocketState.Open) await Socket.SendAsync(data, WebSocketMessageType.Text, true, CancellationToken.None); } finally { SendLock.Release(); } }
    static async Task Main(string[] args)
    {
        try {
            var opts = new Dictionary<string, string>(); for (int i = 0; i + 1 < args.Length; i += 2) opts[args[i]] = args[i + 1];
            if (opts.TryGetValue("-info", out var info)) { try { using var doc = JsonDocument.Parse(info); DefaultChinese = IsChinese(Get(Prop(doc.RootElement, "application"), "language")); } catch (JsonException) { } }
            await Socket.ConnectAsync(new Uri($"ws://127.0.0.1:{opts["-port"]}"), CancellationToken.None);
            await Send(new { @event = opts["-registerEvent"], uuid = opts["-pluginUUID"] });
            var buffer = new byte[8192];
            while (Socket.State == WebSocketState.Open) {
                using var ms = new MemoryStream(); WebSocketReceiveResult part;
                do { part = await Socket.ReceiveAsync(new ArraySegment<byte>(buffer), CancellationToken.None); if (part.MessageType == WebSocketMessageType.Close) return; ms.Write(buffer, 0, part.Count); } while (!part.EndOfMessage && ms.Length < 1024 * 1024);
                using var doc = JsonDocument.Parse(ms.ToArray()); var message = doc.RootElement.Clone();
                _ = HandleSafe(message);
            }
        } catch (Exception e) { Log(e); }
    }
    static async Task HandleSafe(JsonElement msg) { var language = Get(Prop(msg, "payload"), "language"); RequestChinese.Value = language == "" ? null : IsChinese(language); try { await Handle(msg); } catch (Exception e) { Log(e); var context = Get(msg, "context"); if (context != "") { await Send(new { @event = "showAlert", context }); await Inspector(context, new { error = SafeError(e) }); } } finally { RequestChinese.Value = null; } }
    static async Task Handle(JsonElement msg)
    {
        string evt = Get(msg, "event"), context = Get(msg, "context"); if (context == "") return;
        var payload = Prop(msg, "payload");
        if (evt is "willAppear" or "didReceiveSettings") {
            string action = Get(msg, "action");
            if (action != "") Actions[context] = action;
            Hosts[context] = Get(Prop(payload, "settings"), "hostId");
        }
        else if (evt == "willDisappear") { Hosts.TryRemove(context, out _); Actions.TryRemove(context, out _); }
        else if (evt == "keyUp") {
            string? action = Get(msg, "action");
            if (action == "") Actions.TryGetValue(context, out action);
            if (action == LocalAction) {
                StartLocalTerminal();
                await Send(new { @event = "showOk", context });
                return;
            }
            if (action != "" && action != Action && action != null) throw new InvalidOperationException(Tr("未知按键动作。", "Unknown key action."));
            if (!Hosts.TryGetValue(context, out string? id) || string.IsNullOrEmpty(id)) throw new InvalidOperationException(Tr("请先选择 Motty 主机。", "Select a Motty host first."));
            await using var mcp = await Mcp.Connect(); await mcp.Call("terminal_open", new { host_id = id });
            await Send(new { @event = "showOk", context });
        } else if (evt == "sendToPlugin") {
            switch (Get(payload, "command")) {
                case "configure":
                    var token = Get(payload, "token").Trim(); if (token.Length == 0) throw new InvalidOperationException(Tr("请输入 Motty MCP 令牌。", "Enter the Motty MCP token."));
                    var endpoint = Mcp.ValidateEndpoint(Get(payload, "endpoint"));
                    Credential.Save(endpoint.ToString() + "\n" + token);
                    await Inspector(context, new { configured = true, endpoint = endpoint.ToString(), status = Tr("连接信息已保存到 Windows 凭据管理器。", "Connection settings saved to Windows Credential Manager.") }); break;
                case "status":
                    var config = Credential.Load(); await Inspector(context, new { configured = config != null, endpoint = config?.Split('\n')[0] ?? "http://127.0.0.1:17890/mcp" }); break;
                case "list":
                    await using (var mcp = await Mcp.Connect()) { var result = await mcp.Call("list_hosts", new { }); await Inspector(context, new { hosts = Mcp.ParseHosts(result), status = Tr("主机列表已更新。", "Host list updated.") }); } break;
            }
        }
    }
    static void StartLocalTerminal()
    {
        string executable = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Programs", "Motty", "motty.exe");
        if (!File.Exists(executable)) throw new InvalidOperationException(Tr("找不到 Motty 程序，请检查默认安装路径。", "Motty was not found. Check the default installation path."));
        var start = new ProcessStartInfo(executable) { UseShellExecute = false };
        start.ArgumentList.Add("--local-shell");
        start.ArgumentList.Add("--reuse-window");
        using var process = Process.Start(start) ?? throw new InvalidOperationException(Tr("无法启动 Motty。", "Could not start Motty."));
    }
    static Task Inspector(string context, object payload) => Send(new { @event = "sendToPropertyInspector", action = Action, context, payload });
    static string SafeError(Exception e) => e is InvalidOperationException ? e.Message : Tr("操作失败，请检查 Motty 是否可用以及 MCP 连接设置。", "Operation failed. Check that Motty is available and the MCP connection is configured.");
    static void Log(Exception e) { try { File.AppendAllText(Path.Combine(AppContext.BaseDirectory, "plugin.log"), $"{DateTime.Now:u} {e.GetType().Name}: {SafeError(e)}\n"); } catch { } }

    internal sealed class Mcp : IAsyncDisposable
    {
        readonly Uri endpoint; readonly string token; string session = ""; int id;
        Mcp(Uri endpoint, string token) { this.endpoint = endpoint; this.token = token; }
        public static Uri ValidateEndpoint(string text) {
            if (!Uri.TryCreate(text.Trim(), UriKind.Absolute, out var u) || u.Scheme != "http" || u.Host != "127.0.0.1" || !string.IsNullOrEmpty(u.UserInfo) || !string.IsNullOrEmpty(u.Query) || !string.IsNullOrEmpty(u.Fragment) || u.AbsolutePath != "/mcp") throw new InvalidOperationException(Tr("MCP 地址必须是 http://127.0.0.1:端口/mcp。", "The MCP address must be http://127.0.0.1:port/mcp."));
            return u;
        }
        public static async Task<Mcp> Connect() {
            var config = Credential.Load()?.Split('\n', 2); if (config == null || config.Length != 2) throw new InvalidOperationException(Tr("请先在按键设置中配置 Motty MCP 地址和令牌。", "Configure the Motty MCP address and token in the key settings first."));
            var m = new Mcp(ValidateEndpoint(config[0]), config[1]);
            await m.Request("initialize", new { protocolVersion = "2025-03-26", capabilities = new { }, clientInfo = new { name = "Motty OpenDeck", version = "1.0.0" } });
            await m.Request("notifications/initialized", new { }, true); return m;
        }
        async Task<JsonElement> Request(string method, object parameters, bool notification = false) {
            using var req = new HttpRequestMessage(HttpMethod.Post, endpoint);
            req.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
            req.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json")); req.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("text/event-stream"));
            if (session != "") req.Headers.Add("Mcp-Session-Id", session);
            object body = notification ? new { jsonrpc = "2.0", method, @params = parameters } : new { jsonrpc = "2.0", id = ++id, method, @params = parameters };
            req.Content = new StringContent(JsonSerializer.Serialize(body), Encoding.UTF8, "application/json");
            using var response = await Http.SendAsync(req); if (response.StatusCode == HttpStatusCode.Unauthorized) throw new InvalidOperationException(Tr("MCP 令牌无效，请重新配置。", "The MCP token is invalid. Configure it again."));
            if (!response.IsSuccessStatusCode) throw new InvalidOperationException(Tr($"Motty MCP 请求失败（HTTP {(int)response.StatusCode}）。", $"Motty MCP request failed (HTTP {(int)response.StatusCode})."));
            if (response.Headers.TryGetValues("Mcp-Session-Id", out var values)) session = values.First();
            if (notification) return default;
            var text = await response.Content.ReadAsStringAsync();
            if (response.Content.Headers.ContentType?.MediaType == "text/event-stream") text = string.Join("\n", text.Split('\n').Where(x => x.StartsWith("data:")).Select(x => x[5..].TrimStart()));
            using var doc = JsonDocument.Parse(text); var root = doc.RootElement;
            if (root.TryGetProperty("error", out var error)) throw new InvalidOperationException(Tr("Motty MCP 错误：", "Motty MCP error: ") + Get(error, "message"));
            if (method == "initialize" && session == "") throw new InvalidOperationException(Tr("Motty 未返回 MCP 会话 ID，请检查版本。", "Motty did not return an MCP session ID. Check its version."));
            return Prop(root, "result").Clone();
        }
        public async Task<JsonElement> Call(string name, object args) {
            var result = await Request("tools/call", new { name, arguments = args });
            if (Prop(result, "isError").ValueKind == JsonValueKind.True) throw new InvalidOperationException(Tr("Motty 拒绝请求：", "Motty rejected the request: ") + Text(result));
            return result;
        }
        static string Text(JsonElement result) { var contents = Prop(result, "content"); if (contents.ValueKind != JsonValueKind.Array) return ""; return string.Join("\n", contents.EnumerateArray().Where(x => Get(x, "type") == "text").Select(x => Get(x, "text"))); }
        public static object[] ParseHosts(JsonElement result) {
            string text = Text(result); if (text.Trim() == "no hosts are open to agents") return Array.Empty<object>();
            var hosts = new List<object>(); foreach (var line in text.Split('\n', StringSplitOptions.RemoveEmptyEntries)) { int pos = line.IndexOf(": ", StringComparison.Ordinal); if (pos < 1) throw new InvalidOperationException(Tr("无法识别 Motty 返回的主机列表，可能需要更新插件。", "Could not recognize the host list returned by Motty. The plugin may need an update.")); hosts.Add(new { id = line[..pos], name = line[(pos + 2)..].Trim() }); } return hosts.ToArray();
        }
        public ValueTask DisposeAsync() => ValueTask.CompletedTask;
    }

    static class Credential
    {
        static readonly string Target = Environment.GetEnvironmentVariable("MOTTY_DECK_TEST_MODE") == "1" ? "OpenDeck-Motty-MCP-test" : "OpenDeck-Motty-MCP";
        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)] struct CRED { public uint Flags, Type; public string TargetName, Comment; public System.Runtime.InteropServices.ComTypes.FILETIME LastWritten; public uint CredentialBlobSize; public IntPtr CredentialBlob; public uint Persist, AttributeCount; public IntPtr Attributes; public string TargetAlias, UserName; }
        [DllImport("advapi32.dll", EntryPoint = "CredWriteW", CharSet = CharSet.Unicode, SetLastError = true)] static extern bool CredWrite(ref CRED credential, uint flags);
        [DllImport("advapi32.dll", EntryPoint = "CredReadW", CharSet = CharSet.Unicode, SetLastError = true)] static extern bool CredRead(string target, uint type, uint flags, out IntPtr credential);
        [DllImport("advapi32.dll")] static extern void CredFree(IntPtr buffer);
        public static void Save(string value) { byte[] bytes = Encoding.Unicode.GetBytes(value); if (bytes.Length > 2560) throw new InvalidOperationException(Tr("令牌过长。", "The token is too long.")); IntPtr ptr = Marshal.AllocCoTaskMem(bytes.Length); try { Marshal.Copy(bytes, 0, ptr, bytes.Length); var c = new CRED { Type = 1, TargetName = Target, CredentialBlob = ptr, CredentialBlobSize = (uint)bytes.Length, Persist = 2, UserName = "Motty MCP" }; if (!CredWrite(ref c, 0)) throw new InvalidOperationException(Tr("无法保存 Windows 凭据。", "Could not save Windows credentials.")); } finally { Marshal.FreeCoTaskMem(ptr); Array.Clear(bytes); } }
        public static string? Load() { if (!CredRead(Target, 1, 0, out var p)) return null; try { var c = Marshal.PtrToStructure<CRED>(p); byte[] data = new byte[c.CredentialBlobSize]; Marshal.Copy(c.CredentialBlob, data, 0, data.Length); try { return Encoding.Unicode.GetString(data); } finally { Array.Clear(data); } } finally { CredFree(p); } }
    }
}
