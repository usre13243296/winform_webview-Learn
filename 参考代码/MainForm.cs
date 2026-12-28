using System.Runtime.InteropServices;
using System.Text.Json;
using Microsoft.Web.WebView2.Core;

namespace WebView2Starter;

/// <summary>
/// 窗体本体。这一层只做两件事：
///   1. 把 WebView2 启动起来，并把网页目录挂成虚拟域名
///   2. 注册“网页能调用哪些命令”，然后一个一个实现它们
/// </summary>
public partial class MainForm : Form
{
    /// <summary>
    /// 网页文件所在的文件夹：程序输出目录下的 wwwroot。
    /// 也就是 bin\Debug\net10.0-windows\wwwroot —— 靠 csproj 里的复制规则带过来的，
    /// 不用手写死路径，换台电脑、换成 Release 都能用。
    /// </summary>
    private static readonly string WebRoot =
        Path.Combine(AppContext.BaseDirectory, "wwwroot");

    private readonly JsBridge _bridge = new();

    /// <summary>
    /// 定时器。注意这里必须写全 System.Windows.Forms.Timer：
    /// 因为项目开了 ImplicitUsings，System.Threading 也被引进来了，那边同样有个 Timer，
    /// 只写 Timer 编译器会报“二义性”错误。
    /// </summary>
    private readonly System.Windows.Forms.Timer _clockTimer = new() { Interval = 1000 };

    private int _clockTick;   // 定时器推了多少次
    private int _pingCount;   // 网页发了多少条 ping

    public MainForm()
    {
        InitializeComponent();

        RegisterHandlers();                    // 登记网页能调用的命令
        _clockTimer.Tick += ClockTimer_Tick;   // 定时器到点干什么
    }

    protected override void OnLoad(EventArgs e)
    {
        base.OnLoad(e);

        // OnLoad 本身不能标成 async，所以这里用“调用后不管”的写法启动异步初始化。
        // 放心：InitializeWebViewAsync 内部把异常全接住了，不会变成没人管的异常。
        _ = InitializeWebViewAsync();
    }

    /* ======================================================================
     * 一、启动 WebView2
     * ==================================================================== */
    private async Task InitializeWebViewAsync()
    {
        try
        {
            // 1) 初始化 WebView2 环境。这一步会在后台启动基于 Edge 的内核进程，
            //    通常要一两秒 —— 在 await 完成之前，webView.CoreWebView2 一直是 null，绝对不能用！
            await webView.EnsureCoreWebView2Async();

            var core = webView.CoreWebView2;

            // 2) 开发期把开发者工具打开，这样在窗体里按 F12 就能调网页
            core.Settings.AreDevToolsEnabled = true;
            core.Settings.AreDefaultContextMenusEnabled = true;   // 右键菜单（里面有“检查”）

            // 3) ★把 wwwroot 目录映射成一个虚拟域名 https://app.local/ ★
            //    这样网页里的 css/js 相对路径能正常工作，也不会被 file:// 的各种跨域限制拦住。
            //    DenyCors 的意思是：这个目录只给自己的页面用，不允许别的网站跨域来取，更安全。
            core.SetVirtualHostNameToFolderMapping(
                "app.local",
                WebRoot,
                CoreWebView2HostResourceAccessKind.DenyCors);

            // 4) 桥接上线（开始接收网页发来的消息）
            _bridge.Attach(webView);

            // 5) 页面加载完成后打个招呼
            core.NavigationCompleted += Core_NavigationCompleted;

            // 6) 导航到首页。注意：用虚拟域名，不要写成文件路径。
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
                "1. 这个目录里有没有 index.html？\n   " + WebRoot + "\n" +
                "   —— 没有就去检查 csproj 里的复制规则，然后“重新生成”项目\n" +
                "2. NuGet 包 Microsoft.Web.WebView2 装好了吗？\n" +
                "3. 这台电脑装了 WebView2 运行时吗？（Win11 自带，Win10 可能要手动装）",
                "初始化失败",
                MessageBoxButtons.OK,
                MessageBoxIcon.Error);

            Close();
        }
    }

    /* ======================================================================
     * 二、注册网页能调用的命令
     * ==================================================================== */
    /// <summary>
    /// 所有网页能调用的命令都在这里登记。
    /// 以后想加新功能：在这里加一行，再写一个对应的方法，网页那边就能 call 了。
    /// </summary>
    private void RegisterHandlers()
    {
        _bridge.Register("ping", OnPing);
        _bridge.Register("setClockEnabled", OnSetClockEnabled);
        _bridge.Register("selectFolder", OnSelectFolder);
        _bridge.Register("getSystemInfo", OnGetSystemInfo);
    }

    /* ======================================================================
     * 三、各个命令的实现
     * ==================================================================== */

    /// <summary>
    /// 网页发来的单向消息（网页用的是 Bridge.send，不等回复）。
    /// 这里故意改一下窗体标题 —— 让你用肉眼确认消息真的从网页跑到 C# 这边了。
    /// </summary>
    private object? OnPing(JsonElement payload)
    {
        var text = GetString(payload, "text", "(空)");
        if (text.Length > 24)
        {
            text = text[..24] + "…";   // 标题栏塞不下太长的内容
        }

        _pingCount++;
        Text = $"WinForms + WebView2 桥接练习 —— 已收到 {_pingCount} 条 ping，最后一条：{text}";

        return null;   // send() 不需要回复，返回 null 即可
    }

    /// <summary>
    /// 网页上的开关 → 控制 C# 这边的定时器。演示“网页反过来指挥 C#”。
    /// </summary>
    private object? OnSetClockEnabled(JsonElement payload)
    {
        var enabled = GetBool(payload, "enabled", false);

        if (enabled)
        {
            _clockTimer.Start();
        }
        else
        {
            _clockTimer.Stop();
        }

        // 回传“我现在的真实状态”，让网页以 C# 为准，而不是以界面上的开关为准
        return new { enabled = _clockTimer.Enabled };
    }

    /// <summary>
    /// 弹出 WinForms 原生的“选择文件夹”对话框，把选中的路径回传给网页。
    /// 这是网页自己做不到的事情，也是用 WebView2 而不是纯网页的重要理由。
    /// </summary>
    private object? OnSelectFolder(JsonElement payload)
    {
        var title = GetString(payload, "title", "请选择一个文件夹");

        using var dialog = new FolderBrowserDialog
        {
            Description = title,
            UseDescriptionForTitle = true,   // 让 Description 显示在对话框标题上
            ShowNewFolderButton = true
        };

        // 给个合理的默认位置，省得用户从“此电脑”一层层点进去
        var documents = Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments);
        if (Directory.Exists(documents))
        {
            dialog.SelectedPath = documents;
        }

        // 注意：对话框是模态的，用户不关掉它，这个方法就不会返回，网页那边的 await 就一直等。
        // 所以网页调用这个命令时必须把超时时间调大（见 wwwroot/js/app.js 里的 120000 毫秒）。
        var result = dialog.ShowDialog(this);

        return new
        {
            cancelled = result != DialogResult.OK,
            path = result == DialogResult.OK ? dialog.SelectedPath : ""
        };
    }

    /// <summary>
    /// 返回一个“复杂对象”。C# 的 Dictionary 会自动变成 JSON 对象传到网页，
    /// 网页那边用 Object.keys() 遍历就行，两边都不用手动转换。
    /// </summary>
    private object? OnGetSystemInfo(JsonElement payload)
    {
        var info = new Dictionary<string, string>
        {
            ["机器名"] = Environment.MachineName,
            ["当前用户"] = Environment.UserName,
            ["操作系统"] = RuntimeInformation.OSDescription,
            ["操作系统版本"] = Environment.OSVersion.VersionString,
            [".NET 版本"] = RuntimeInformation.FrameworkDescription,
            ["本程序是 64 位吗"] = Environment.Is64BitProcess ? "是" : "否",
            ["进程号"] = Environment.ProcessId.ToString(),
            ["C# 侧当前时间"] = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss.fff"),
            ["网页文件目录"] = WebRoot
        };

        return info;
    }

    /* ======================================================================
     * 四、C# 主动推给网页的消息
     * ==================================================================== */

    /// <summary>
    /// 定时器每秒触发一次：把时间推给网页。
    /// </summary>
    private void ClockTimer_Tick(object? sender, EventArgs e)
    {
        _clockTick++;

        // 网页那边靠 Bridge.on("clock", ...) 接收。类型名两边要一模一样。
        _bridge.Send("clock", new
        {
            time = DateTime.Now.ToString("HH:mm:ss"),
            counter = _clockTick
        });
    }

    /// <summary>
    /// 窗体尺寸变化时，把新的尺寸推给网页。
    /// </summary>
    protected override void OnResize(EventArgs e)
    {
        base.OnResize(e);

        // 提醒：拖动窗体边框时这个事件一秒能触发几十次，真实项目里一般要加“节流”
        // （比如 100 毫秒最多发一次），否则消息会刷屏。这里故意保持简单，
        // 让你亲眼看到消息风暴长什么样 —— 消息日志面板刷得飞快就是这个原因。
        _bridge.Send("windowSize", new
        {
            width = ClientSize.Width,
            height = ClientSize.Height
        });
    }

    /// <summary>
    /// 页面加载完成。
    /// </summary>
    private void Core_NavigationCompleted(object? sender, CoreWebView2NavigationCompletedEventArgs e)
    {
        if (!e.IsSuccess)
        {
            MessageBox.Show(
                "页面加载失败：" + e.WebErrorStatus + "\n\n" +
                "先确认这个目录里确实有 index.html：\n" + WebRoot,
                "加载失败",
                MessageBoxButtons.OK,
                MessageBoxIcon.Warning);
            return;
        }

        // 这里才推第一条消息，是有讲究的：
        // 页面加载完 = 它的脚本已经执行完 = Bridge.on(...) 的监听器已经注册好了。
        // 如果在这之前就推送，消息会石沉大海，网页什么也收不到。
        _bridge.Send("appReady", new
        {
            version = "1.0",
            message = "C# 已经准备好接收网页的命令",
            clockEnabled = _clockTimer.Enabled
        });

        _clockTimer.Start();
    }

    /// <summary>
    /// 窗体关闭时收拾定时器。
    /// 说明：实测下来，定时器没停也不影响进程退出，所以这里属于"规范做法"而不是"必需"。
    /// 但保持这个习惯有好处 —— 以后换成后台任务、串口、网络连接这类资源时，
    /// 这种清理就是必需的，那时你已经习惯了。
    /// </summary>
    protected override void OnFormClosed(FormClosedEventArgs e)
    {
        _clockTimer.Stop();
        _clockTimer.Dispose();
        base.OnFormClosed(e);
    }

    /* ======================================================================
     * 五、解析 payload 的小工具
     *
     * 网页可能没传 payload，也可能传了个类型不对的值。
     * 所以千万别写 payload.GetProperty("text").GetString() 这种链式调用 ——
     * 网页少传一个字段，C# 这边就直接抛异常了。
     * ==================================================================== */

    private static string GetString(JsonElement payload, string name, string fallback)
    {
        // ValueKind 不是 Object，说明网页压根没传 payload
        if (payload.ValueKind != JsonValueKind.Object)
        {
            return fallback;
        }

        if (payload.TryGetProperty(name, out var element) && element.ValueKind == JsonValueKind.String)
        {
            return element.GetString() ?? fallback;
        }

        return fallback;
    }

    private static bool GetBool(JsonElement payload, string name, bool fallback)
    {
        if (payload.ValueKind != JsonValueKind.Object)
        {
            return fallback;
        }

        if (payload.TryGetProperty(name, out var element))
        {
            if (element.ValueKind == JsonValueKind.True)
            {
                return true;
            }

            if (element.ValueKind == JsonValueKind.False)
            {
                return false;
            }
        }

        return fallback;
    }
}
