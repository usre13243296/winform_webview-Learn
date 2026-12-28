// ============================================================================
// 最小骨架模板 —— 一个干净的起点
//
// 这份文件只做三件事：
//   ① 启动 WebView2
//   ② 把 wwwroot 目录挂成虚拟域名 https://app.local/
//   ③ 留一个"收到网页消息"的空壳（现在只把原文显示在窗口标题上）
//
// 不含任何业务功能。想加东西的时候，看 怎么用.md 最后那张表。
//
// ⚠ 用之前改这三处：
//   1. 下面的 namespace 改成你自己的项目名
//   2. 确认窗体上的 WebView2 控件 Name 是 webView、Dock 是 Fill
//   3. 确认 csproj 里有 wwwroot 的复制规则（见 怎么用.md 第 2 步）
// ============================================================================

using Microsoft.Web.WebView2.Core;

namespace WebView2Starter;              // ← 改成你自己项目的命名空间

public partial class Form1 : Form
{
    public Form1()
    {
        InitializeComponent();
    }

    /// <summary>
    /// 窗体加载时启动。用重写 OnLoad 而不是挂 Load 事件 ——
    /// 这样不会因为设计器里的 Load += ... 而触发两次（详见 怎么用.md）。
    ///
    /// OnLoad 本身不能标 async，所以这里用"_ = ..."表示"启动一个异步方法，
    /// 但故意不等它"（那个下划线就是"我不要这个名字"的意思）。
    /// 好在 InitializeAsync 内部把异常全接住了，不会变成没人管的异常。
    /// </summary>
    protected override void OnLoad(EventArgs e)
    {
        base.OnLoad(e);
        _ = InitializeAsync();
    }

    private async Task InitializeAsync()
    {
        try
        {
            // ① 初始化 WebView2 环境。这一步会在后台启动基于 Edge 的内核进程，
            //    通常要一两秒。在 await 完成之前，webView.CoreWebView2 一直是 null，绝对不能用！
            await webView.EnsureCoreWebView2Async();

            // 开发期把开发者工具打开，这样在窗体里按 F12 就能调网页
            webView.CoreWebView2.Settings.AreDevToolsEnabled = true;

            // ② ★ 把 wwwroot 目录映射成虚拟域名 https://app.local/ ★
            //    这样网页里的 css/js 相对路径能正常工作，也不会被 file:// 的各种跨域限制拦住。
            //    DenyCors 的意思是：这个目录只给自己的页面用，不允许别的网站跨域来取，更安全。
            webView.CoreWebView2.SetVirtualHostNameToFolderMapping(
                "app.local",
                Path.Combine(AppContext.BaseDirectory, "wwwroot"),
                CoreWebView2HostResourceAccessKind.DenyCors);

            // ③ 开始接收网页发来的消息
            webView.CoreWebView2.WebMessageReceived += WebView_WebMessageReceived;

            // 打开首页。注意：用虚拟域名，不要写成 file:// 的文件路径。
            webView.Source = new Uri("https://app.local/index.html");
        }
        catch (Exception ex)
        {
            // 初始化失败基本就两种原因：wwwroot 没复制到输出目录 / 没装 WebView2 运行时。
            // 与其甩一个英文异常，不如直接告诉你按什么顺序查。
            MessageBox.Show(
                "WebView2 初始化失败，程序没法继续。\n\n" +
                "错误信息：" + ex.Message + "\n\n" +
                "按这个顺序排查：\n" +
                "1. 下面这个目录里有没有 index.html？\n   " +
                Path.Combine(AppContext.BaseDirectory, "wwwroot") + "\n" +
                "   —— 没有的话，检查 csproj 里的复制规则，然后“重新生成”\n" +
                "2. NuGet 包 Microsoft.Web.WebView2 装好了吗？\n" +
                "3. 这台电脑装了 WebView2 运行时吗？（Win11 自带，Win10 可能要手动装）",
                "初始化失败", MessageBoxButtons.OK, MessageBoxIcon.Error);

            Close();
        }
    }

    /// <summary>
    /// 网页每发来一条消息，就进这里一次。
    ///
    /// 现在这里只做一件事：把原始 JSON 显示在窗口标题上，
    /// 让你用肉眼确认"网页 → C# 这条路通了"。
    ///
    /// 注意用的是 WebMessageAsJson（不是 TryGetWebMessageAsString）——
    /// 对"对象消息"用后者会抛 System.ArgumentException。
    /// </summary>
    private void WebView_WebMessageReceived(object? sender, CoreWebView2WebMessageReceivedEventArgs e)
    {
        var json = e.WebMessageAsJson;

        System.Diagnostics.Debug.WriteLine($"[骨架] 网页 → C#  {json}");

        Text = "收到：" + json;

        // ↓↓↓ 接下来想做什么，就写在这里（或者按第 5、6 步把它改成"按命令名分派"）↓↓↓
        //
        //   想回一句话给网页？
        //       webView.CoreWebView2.PostWebMessageAsJson(
        //           "{\"type\":\"helloBack\",\"data\":{\"text\":\"C# 收到了\"}}");
        //       —— 或者先看第 5 步的 JsonSerializer 写法，比手拼字符串安全
        //
        //   想知道"网页想让我干什么"？
        //       用 JsonDocument.Parse(json) 取里面的 type 字段 —— 第 5 步第 3 关
        //
        //   想实现"网页提问、C# 回答"（await）？
        //       先读第 6 步上，再读第 6 步下
        // ↑↑↑ ↑↑↑
    }
}
