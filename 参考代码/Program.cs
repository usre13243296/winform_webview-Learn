namespace WebView2Starter;

static class Program
{
    /// <summary>
    /// 应用程序的主入口点。
    /// </summary>
    [STAThread]   // WinForms 必须在“单线程单元”里跑，这个特性不能删
    static void Main()
    {
        // 这一句是 .NET 6 以后 WinForms 的标准入口配置，
        // 它会去读 csproj 里的 ApplicationHighDpiMode / ApplicationDefaultFont 之类的设置。
        //
        // ⚠ 别换成 Application.EnableVisualStyles() + Application.SetCompatibleTextRenderingDefault(false)
        //   那套老写法 —— 那是 .NET Framework 教程里的写法，混着用会导致界面显示异常。
        ApplicationConfiguration.Initialize();

        // 注意：如果你新建项目时窗体叫 Form1，而我的参考文件里叫 MainForm，
        // 这里就要写 new MainForm()。两边名字必须对得上。
        Application.Run(new MainForm());
    }
}
