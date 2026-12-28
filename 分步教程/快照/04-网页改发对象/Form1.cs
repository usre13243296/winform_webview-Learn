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
        // ★ 换了读法：WebMessageAsJson 能把网页发来的东西（不管是文字还是对象）读成一段 JSON 文本 ★
        //   以前用的 TryGetWebMessageAsString 只认文字，碰到对象会报错
        Text = "C# 收到：" + e.WebMessageAsJson;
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

    // ========== 发：C# → 网页（每秒一次）==========
    private void Timer_Tick(object? sender, EventArgs e)
    {
        _tickCount++;

        webView.CoreWebView2.PostWebMessageAsString(
            "第 " + _tickCount + " 次推送，时间 " + DateTime.Now.ToString("HH:mm:ss"));
    }
}
