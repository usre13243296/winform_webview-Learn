using System.Diagnostics;
using System.Text.Json;
using Microsoft.Web.WebView2.WinForms;

namespace WebView2Starter;

/// <summary>
/// 这是网页那一侧 bridge.js 的 C# 对应物，负责三件事：
///
///   1. 收：把网页发来的 JSON 解析出来，按 type 找到对应的处理方法
///   2. 回：如果网页用的是 call()（消息里带 id），自动把处理结果回传过去
///   3. 推：C# 主动往网页推消息
///
/// 也就是说：消息信封长什么样、出了问题怎么回话，全都在这里统一处理掉；
/// MainForm 里只需要“注册命令 + 写方法”，不用关心 JSON 细节。
/// </summary>
public class JsBridge
{
    // 命令名 -> 处理方法。
    // 处理方法的约定：给我网页传来的 payload，我还给你要回传的数据（没什么要回的就返回 null）。
    private readonly Dictionary<string, Func<JsonElement, object?>> _handlers = new();

    private WebView2? _webView;

    /// <summary>
    /// 让桥接上线（订阅网页发来的消息）。
    /// 必须在 await webView.EnsureCoreWebView2Async() 成功之后才可以调用。
    /// </summary>
    public void Attach(WebView2 webView)
    {
        // CoreWebView2 就是 WebView2 内核的“遥控器”，初始化完成前它一直是 null。
        // 这里用 ?? throw 提前拦住，免得你在别处遇到莫名其妙的 NullReferenceException。
        var core = webView.CoreWebView2
            ?? throw new InvalidOperationException(
                "CoreWebView2 还没准备好。请先 await webView.EnsureCoreWebView2Async()，" +
                "成功之后再调用 Attach()。");

        _webView = webView;

        core.WebMessageReceived += (sender, e) =>
        {
            // 关键细节：这里必须用 WebMessageAsJson，不能用 TryGetWebMessageAsString()。
            // 我们收发的是 JSON 对象，用字符串那套方法会抛异常或者拿到奇怪的东西。
            OnMessageReceived(e.WebMessageAsJson);
        };
    }

    /// <summary>
    /// 注册一条网页可以调用的命令。
    /// 想加新功能，就在这里登记一行，再写一个对应的方法即可。
    /// </summary>
    /// <param name="type">命令名。必须和网页里写的字符串完全一致，区分大小写！</param>
    /// <param name="handler">处理方法：接收 payload，返回要回传给网页的数据</param>
    public void Register(string type, Func<JsonElement, object?> handler)
    {
        _handlers[type] = handler;
    }

    /// <summary>
    /// C# → 网页：主动推一条消息。网页那边用 Bridge.on(类型, 处理函数) 接收。
    /// </summary>
    public bool Send(string type, object? data)
    {
        var core = _webView?.CoreWebView2;
        if (core == null)
        {
            // 两种情况会走到这里：WebView2 还没初始化完；窗体已经关掉了。
            // 直接返回 false 就好，千万别在这里抛异常 —— 否则关窗口时容易满屏报错。
            return false;
        }

        var envelope = new
        {
            kind = "push",
            type,
            data
        };

        var json = JsonSerializer.Serialize(envelope);
        core.PostWebMessageAsJson(json);

        // 输出到 Visual Studio 的“输出”窗口（调试时看：调试 → 窗口 → 输出，选“调试”）
        Debug.WriteLine($"[桥] C# → 网页          {json}");
        return true;
    }

    /// <summary>
    /// 处理网页发来的一条原始 JSON 消息。
    /// </summary>
    private void OnMessageReceived(string rawJson)
    {
        Debug.WriteLine($"[桥] 网页 → C#          {rawJson}");

        // 先把 id 默认成空字符串：有 id 说明网页在等回复（call），没 id 说明只是通知一声（send）
        var id = "";

        try
        {
            using var doc = JsonDocument.Parse(rawJson);
            var root = doc.RootElement;

            if (root.TryGetProperty("id", out var idElement))
            {
                id = idElement.GetString() ?? "";
            }

            var type = root.TryGetProperty("type", out var typeElement)
                ? typeElement.GetString()
                : null;

            // 网页没有传 payload 时，这里得到的是 default(JsonElement)，它的 ValueKind 是 Undefined。
            // 所以取字段之前一定要先判断，不能直接 GetProperty —— 见 MainForm 里的 GetString/GetBool。
            var payload = root.TryGetProperty("payload", out var payloadElement)
                ? payloadElement
                : default;

            if (string.IsNullOrEmpty(type))
            {
                Reply(id, false, null, "这条消息里没有 type 字段，C# 不知道该调用哪个命令。");
                return;
            }

            if (!_handlers.TryGetValue(type, out var handler))
            {
                // 命令名写错是新手最容易踩的坑，所以把“C# 这边到底注册了哪些命令”一起回给你看
                var known = string.Join("、", _handlers.Keys);
                Reply(id, false, null,
                    $"C# 侧没有注册名为 \"{type}\" 的命令。目前注册的命令有：{known}");
                return;
            }

            var data = handler(payload);
            Reply(id, true, data, null);
        }
        catch (Exception ex)
        {
            // 这段 catch 是整个桥里最重要的几行，它挡住了两类要命的问题：
            //   1. 处理方法里抛异常 → 程序不会崩溃
            //   2. 网页的 await 不会永远卡在那里 → 失败原因会作为“失败的回复”送回去，
            //      网页那边 await 直接抛出来，你一眼就能看到 C# 出了什么事
            Debug.WriteLine($"[桥] 处理失败：{ex}");
            Reply(id, false, null, $"{ex.GetType().Name}: {ex.Message}");
        }
    }

    /// <summary>
    /// 回包。只有网页用 call() 发来的请求（带 id）才需要回，用 send() 发来的不回。
    /// </summary>
    private void Reply(string id, bool ok, object? data, string? error)
    {
        if (string.IsNullOrEmpty(id))
        {
            return;   // 单向消息：C# 只负责做，不负责回话
        }

        var core = _webView?.CoreWebView2;
        if (core == null)
        {
            return;
        }

        // 这里用了匿名类型。System.Text.Json 会按属性名原样生成 JSON 的字段名，
        // 所以网页收到的就是 { "id":..., "kind":"reply", "ok":true, "data":..., "error":null }
        var envelope = new
        {
            id,
            kind = "reply",
            ok,
            data,
            error
        };

        var json = JsonSerializer.Serialize(envelope);
        core.PostWebMessageAsJson(json);
        Debug.WriteLine($"[桥] C# → 网页（回复）   {json}");
    }
}
