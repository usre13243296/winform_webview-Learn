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
        // 第一句：等 WebView2 的内核启动完成。第一次运行要一两秒。
        // ★ 少了这一句，后面设网址会"什么也不发生"，而且不报任何错 ★
        await webView.EnsureCoreWebView2Async();

        // 第二句：让它打开一个网页
        webView.Source = new Uri("https://www.bing.com");
    }
}
