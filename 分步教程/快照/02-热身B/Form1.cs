using Microsoft.Web.WebView2.Core;

namespace WebView2Lab;

public partial class Form1 : Form
{
    public Form1()
    {
        InitializeComponent();
    }

    // 窗体一加载就执行。它是由 Form1.Designer.cs 里那行 "Load += Form1_Load;" 接上的。
    private async void Form1_Load(object? sender, EventArgs e)
    {
        // 等 WebView2 的内核启动完成（热身 A 讲过）
        await webView.EnsureCoreWebView2Async();

        // ★ 新增：把程序目录里的 wwwroot 文件夹，挂成一个虚拟域名 https://app.local/ ★
        //   第一个参数：虚拟域名，自己起的名字
        //   第二个参数：要挂出去的文件夹。AppContext.BaseDirectory 就是程序运行时所在的目录
        //   第三个参数：DenyCors = 这个目录只给自己的页面用，别的网站不能跨域来取
        webView.CoreWebView2.SetVirtualHostNameToFolderMapping(
            "app.local",
            Path.Combine(AppContext.BaseDirectory, "wwwroot"),
            CoreWebView2HostResourceAccessKind.DenyCors);

        // ★ 改：网址从 bing.com 换成虚拟域名下的 index.html ★
        webView.Source = new Uri("https://app.local/index.html");
    }
}
