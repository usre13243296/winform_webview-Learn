// 文件名以 .Designer.cs 结尾时，编译器会把整个文件当成“自动生成的代码”，
// 对可空引用类型的检查规则和普通文件不一样。加上这一行显式关掉检查，
// 才不会有莫名其妙的 CS8625 / CS8669 警告。
// （Visual Studio 自己生成的设计器文件里也有这一行，照着留着就行。）
#nullable disable

namespace WebView2Starter;

partial class MainForm
{
    /// <summary>
    /// 设计器用的容器。窗体上如果放了 Timer、ImageList 这类需要释放的组件，
    /// 它们会挂在这个容器上，随窗体一起被清理。
    /// </summary>
    private System.ComponentModel.IContainer components = null;

    /// <summary>
    /// 清理正在使用的资源。
    /// </summary>
    /// <param name="disposing">如果应释放托管资源，为 true；否则为 false。</param>
    protected override void Dispose(bool disposing)
    {
        if (disposing && components != null)
        {
            components.Dispose();
        }

        base.Dispose(disposing);
    }

    #region Windows Form Designer generated code

    /// <summary>
    /// 设计器支持所需的方法 —— 不要用代码编辑器修改此方法的内容。
    /// 拖控件时这里是自动生成的；手工加 WebView2 的话就是把下面几行照抄进去。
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
        webView.Size = new Size(1100, 700);
        webView.TabIndex = 0;

        // 
        // MainForm
        // 
        AutoScaleMode = AutoScaleMode.Font;
        ClientSize = new Size(1100, 700);
        Controls.Add(webView);
        MinimumSize = new Size(760, 480);
        Name = "MainForm";
        StartPosition = FormStartPosition.CenterScreen;
        Text = "WinForms + WebView2 桥接练习";

        ((System.ComponentModel.ISupportInitialize)webView).EndInit();
        ResumeLayout(false);
    }

    #endregion

    /// <summary>
    /// 窗体上唯一的控件。声明成字段，MainForm.cs 里才能直接用 webView 这个名字。
    /// </summary>
    private Microsoft.Web.WebView2.WinForms.WebView2 webView;
}
