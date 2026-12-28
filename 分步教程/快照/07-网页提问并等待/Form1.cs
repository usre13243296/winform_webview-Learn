using System.Text.Json;
using Microsoft.Web.WebView2.Core;

namespace WebView2Lab;

public partial class Form1 : Form
{
    // 定时器：每 1000 毫秒（1 秒）触发一次 Tick 事件。
    // 必须写全名 System.Windows.Forms.Timer（原因见教程"卡住了看这里"）
    private readonly System.Windows.Forms.Timer _timer = new() { Interval = 1000 };

    // 一共推送了多少次
    private int _tickCount;

    public Form1()
    {
        InitializeComponent();
    }

    private async void Form1_Load(object? sender, EventArgs e)
    {
        await webView.EnsureCoreWebView2Async();

        webView.CoreWebView2.SetVirtualHostNameToFolderMapping(
            "app.local",
            Path.Combine(AppContext.BaseDirectory, "wwwroot"),
            CoreWebView2HostResourceAccessKind.DenyCors);

        webView.CoreWebView2.WebMessageReceived += WebView_WebMessageReceived;
        webView.CoreWebView2.NavigationCompleted += Core_NavigationCompleted;
        _timer.Tick += Timer_Tick;

        webView.Source = new Uri("https://app.local/index.html");
    }

    // ========== 收：网页 → C# ==========
    private void WebView_WebMessageReceived(object? sender, CoreWebView2WebMessageReceivedEventArgs e)
    {
        var json = e.WebMessageAsJson;

        // 把 JSON 文本变成"可以按名字取字段"的结构。
        // 前面的 using 表示：用完自动释放它占的内存（见教程里的说明）
        using var doc = JsonDocument.Parse(json);
        var root = doc.RootElement;          // 最外层的那个大括号 { ... }

        // 按名字取 type 字段。TryGetProperty：找得到返回 true，找不到返回 false，不会报错
        string type = "(没有 type 字段)";
        if (root.TryGetProperty("type", out var typeElement))
        {
            type = typeElement.GetString() ?? "";
        }

        // ★ 新增：取 id（号牌）。有 id = 网页在等回答；没有 id = 只是通知一声 ★
        // string? 里的问号表示：这个变量可以是空的（没有 id 时就是 null）
        string? id = null;
        if (root.TryGetProperty("id", out var idElement))
        {
            id = idElement.GetString();
        }

        // 取 payload 里面的 text。payload 是套在里面的另一个对象，所以要分两步取
        string text = "(没有 text 字段)";
        if (root.TryGetProperty("payload", out var payload))
        {
            if (payload.TryGetProperty("text", out var textElement))
            {
                text = textElement.GetString() ?? "";
            }
        }

        Text = "C# 收到 type=" + type + "，id=" + (id ?? "(无)") + "，内容是：" + text;

        if (type == "greet")
        {
            ReplyGreet(text);
        }
        // ★ 新增：回答"现在几点" ★
        else if (type == "getTime")
        {
            Reply(id, new
            {
                time = DateTime.Now.ToString("HH:mm:ss"),
                date = DateTime.Now.ToString("yyyy-MM-dd")
            });
        }
    }

    // ========== 发：C# → 网页 ==========
    // 把 C# 对象变成 JSON 文本发给网页。以后所有"发对象给网页"都走这个方法
    private void SendJson(object message)
    {
        var json = JsonSerializer.Serialize(message);            // C# 对象 → JSON 文本
        webView.CoreWebView2.PostWebMessageAsJson(json);         // 把 JSON 发给网页
    }

    /// <summary>
    /// 回答提问：把 id 和数据一起发回网页。网页靠这个 id 认出"这是在回答我的那个问题"。
    /// 只有带 id 的消息（网页用 call 发的）才需要回。
    /// </summary>
    private void Reply(string? id, object data)
    {
        if (id == null)
        {
            return;     // 没有 id = 网页只是通知一声，不用回答
        }

        SendJson(new { id, ok = true, data });
    }

    // 回复问候：发一个对象给网页
    private void ReplyGreet(string text)
    {
        SendJson(new
        {
            type = "greetReply",
            text = "C# 收到你的问候了：" + text,
            at = DateTime.Now.ToString("HH:mm:ss")
        });
    }

    // ========== 网页加载完成 → 启动定时器 ==========
    private void Core_NavigationCompleted(object? sender, CoreWebView2NavigationCompletedEventArgs e)
    {
        if (!e.IsSuccess)
        {
            MessageBox.Show("页面加载失败：" + e.WebErrorStatus);
            return;
        }

        // 页面加载完 = 网页的脚本已经跑完 = 它那边的"信箱"挂好了。现在推送才收得到。
        _timer.Start();
    }

    // ========== 推送：每秒一次，发的也是对象 ==========
    private void Timer_Tick(object? sender, EventArgs e)
    {
        _tickCount++;

        SendJson(new
        {
            type = "clock",
            time = DateTime.Now.ToString("HH:mm:ss"),
            count = _tickCount
        });
    }
}
