// ⚠ 这个文件只在"你想手写设计器、不用 VS 拖控件"的时候才需要。
//   如果你是用 VS 拖控件建的项目，请用 VS 自己生成的那份，别拿这份覆盖 ——
//   否则会丢掉你自己的布局设置，而且 Form1.cs 里的 webView 可能会重复声明。
//
// 要用这份的话，记得改两处：
//   1. namespace 改成你自己的项目名
//   2. 类名 Form1 和你的 Form1.cs 必须完全一致（这是分部类，错一个字母都不行）

#nullable disable
// ↑ 文件名以 .Designer.cs 结尾时，编译器把它当"自动生成的代码"，
//   可空引用类型的检查规则不一样。加上这一行显式关掉，才不会有莫名其妙的
//   CS8625 / CS8669 警告。（VS 自己生成的设计器文件里也有这一行。）

namespace WebView2Starter;              // ← 改成你自己项目的命名空间

partial class Form1
{
    /// <summary>
    /// 设计器用的容器。窗体上如果放了 Timer、ImageList 这类需要释放的组件，
    /// 它们会挂在这个容器上，随窗体一起被清理。
    /// </summary>
    private System.ComponentModel.IContainer components = null;

    protected override void Dispose(bool disposing)
    {
        if (disposing && components != null)
        {
            components.Dispose();
        }

        base.Dispose(disposing);
    }

    /// <summary>
    /// 设计器支持所需的方法 —— 拖控件时这里是自动生成的。
    /// 用手写的话，就是把"一个铺满窗体的 WebView2"这几行照抄进去。
    /// </summary>
    private void InitializeComponent()
    {
        components = new System.ComponentModel.Container();

        webView = new Microsoft.Web.WebView2.WinForms.WebView2();
        ((System.ComponentModel.ISupportInitialize)webView).BeginInit();
        SuspendLayout();

        // 
        // webView —— 铺满整个窗体
        // 
        webView.DefaultBackgroundColor = Color.White;   // 页面加载前先铺白底，免得闪一下黑
        webView.Dock = DockStyle.Fill;
        webView.Name = "webView";
        webView.Size = new Size(1000, 700);
        webView.TabIndex = 0;

        // 
        // Form1
        // 
        AutoScaleMode = AutoScaleMode.Font;
        ClientSize = new Size(1000, 700);
        Controls.Add(webView);
        MinimumSize = new Size(640, 420);
        Name = "Form1";
        StartPosition = FormStartPosition.CenterScreen;
        Text = "我的第一个本地网页";

        // ⚠ 注意：这里【不写】Load += Form1_Load;
        //   因为 Form1.cs 用的是 protected override void OnLoad(...)，
        //   不需要挂 Load 事件。两处同时写会让加载逻辑跑两遍。

        ((System.ComponentModel.ISupportInitialize)webView).EndInit();
        ResumeLayout(false);
    }

    /// <summary>
    /// 窗体上唯一的控件。必须声明成字段，Form1.cs 里才能直接用 webView 这个名字。
    /// （漏了这一行，Form1.cs 会满屏"当前上下文中不存在名称 webView"）
    /// </summary>
    private Microsoft.Web.WebView2.WinForms.WebView2 webView;
}
