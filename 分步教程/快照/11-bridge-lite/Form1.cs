using System.Diagnostics;                 // 为了用 Debug.WriteLine 打日志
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

    // 整个启动过程包进 try / catch：
    //   Form1_Load 是 async void，它里面抛出的异常没有任何人能接住，程序会直接崩掉。
    //   而"没装 WebView2 运行时""找不到网页文件"都会在这里抛异常，
    //   所以必须自己接住，再用一个看得懂的弹窗告诉用户怎么办。
    private async void Form1_Load(object? sender, EventArgs e)
    {
        try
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
        catch (Exception ex)
        {
            MessageBox.Show(
                "WebView2 初始化失败，程序没法继续。\n\n" +
                "错误信息：" + ex.Message + "\n\n" +
                "按这个顺序排查：\n" +
                "1. 这个目录里有没有 index.html？\n   " +
                Path.Combine(AppContext.BaseDirectory, "wwwroot") + "\n" +
                "   没有的话，检查 csproj 里的复制规则，然后重新运行\n" +
                "2. 用 dotnet build 看看有没有错误\n" +
                "3. 这台电脑装了 WebView2 运行时吗？（Win11 自带，Win10 可能要手动装）",
                "初始化失败", MessageBoxButtons.OK, MessageBoxIcon.Error);

            Close();
        }
    }

    // ========== 收：网页 → C# ==========
    private void WebView_WebMessageReceived(object? sender, CoreWebView2WebMessageReceivedEventArgs e)
    {
        var json = e.WebMessageAsJson;

        // 日志。每条进来的消息都打出来。用 F5 运行时，在 VS Code 的"调试控制台"里能看到
        Debug.WriteLine("[桥] 网页 → C#  " + json);

        // id 写在 try 的外面声明，因为下面 catch 里回包也要用到它
        string? id = null;

        try
        {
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

            // 取 id（号牌）。有 id = 网页在等回答；没有 id = 只是通知一声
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

            // 这张表就是"网页能调用哪些命令"。想加新功能：加一个 case，再写一个对应的方法
            switch (type)
            {
                case "greet":
                    // 通知（没有 id）：收到就回一句问候
                    ReplyGreet(text);
                    break;

                case "getTime":
                    // 提问（有 id）：回答
                    Reply(id, new
                    {
                        time = DateTime.Now.ToString("HH:mm:ss"),
                        date = DateTime.Now.ToString("yyyy-MM-dd")
                    });
                    break;

                default:
                    // 不认识这个命令，也要回话！不然网页的 await 会永远等下去
                    ReplyError(id, "C# 侧没有注册名为 \"" + type + "\" 的命令。目前支持：greet、getTime");
                    break;
            }
        }
        catch (Exception ex)
        {
            // 兜底：不管是解析失败，还是上面某个命令处理时出了错，都变成一条"失败的回复"发回网页。
            //   不这么做的话，异常会被 WebView2 悄悄吞掉：程序不崩，但你什么也看不到，
            //   网页那边则要傻等到超时。
            Debug.WriteLine("[桥] 处理失败：" + ex);
            ReplyError(id, ex.GetType().Name + ": " + ex.Message);
        }
    }

    // ========== 发：C# → 网页 ==========
    // 把 C# 对象变成 JSON 文本发给网页。以后所有"发对象给网页"都走这个方法
    private void SendJson(object message)
    {
        var json = JsonSerializer.Serialize(message);            // C# 对象 → JSON 文本
        webView.CoreWebView2.PostWebMessageAsJson(json);         // 把 JSON 发给网页

        Debug.WriteLine("[桥] C# → 网页  " + json);               // 日志：每条发出去的消息
    }

    /// <summary>
    /// 回答提问（成功）：把 id 和数据一起发回网页。
    /// 全篇只有两种消息形状，都是"信封 + data 里装货"：
    ///   回答提问：{ id, ok, data } 或 { id, ok, error }
    ///   主动推送：{ type, data }
    /// </summary>
    private void Reply(string? id, object data)
    {
        if (id == null)
        {
            return;     // 没有 id = 网页只是通知一声，不用回答
        }

        SendJson(new { id, ok = true, data });
    }

    /// <summary>
    /// 回答提问（失败）：把 id 和失败的原因一起发回网页。
    /// 只要网页在等（有 id），不管是成功还是失败，都必须回一句。
    /// </summary>
    private void ReplyError(string? id, string error)
    {
        if (id == null)
        {
            return;
        }

        SendJson(new { id, ok = false, error });
    }

    // 推送：回复问候。★ 第 11 步改：真正的内容包在 data 里面 ★
    private void ReplyGreet(string text)
    {
        SendJson(new
        {
            type = "greetReply",
            data = new
            {
                text = "C# 收到你的问候了：" + text,
                at = DateTime.Now.ToString("HH:mm:ss")
            }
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

    // ========== 推送：每秒一次。★ 第 11 步改：真正的内容包在 data 里面 ★ ==========
    private void Timer_Tick(object? sender, EventArgs e)
    {
        _tickCount++;

        SendJson(new
        {
            type = "clock",
            data = new
            {
                time = DateTime.Now.ToString("HH:mm:ss"),
                count = _tickCount
            }
        });
    }
}
