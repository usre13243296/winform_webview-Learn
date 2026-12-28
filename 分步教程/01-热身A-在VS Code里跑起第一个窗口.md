# 01 · 热身 A：在 VS Code 里跑起第一个窗口

**目标：一个 WinForms 窗口，里面显示一个网页（bing.com）。**
不要消息、不要交互，就这么多。这一步主要是把 VS Code 这套工作流跑通。

预计时间：**20 分钟**（第一次编译会慢一点）。

> 这是复习：内容和你以前在 Visual Studio 里做的"第 1 步"是一样的，只是换了一种更省事的做法——
> 不用拖控件，全程只敲命令和代码。

---

## 第 1 段：新建项目

1. 在 `WinForms练习` 文件夹下新建一个文件夹，起名 **`WebView2Lab`**
2. 打开 VS Code → **文件 → 打开文件夹** → 选中 `WebView2Lab` → 选择文件夹
   - 如果弹出"是否信任此文件夹中的作者"→ 点 **信任**
3. 打开终端：菜单 **查看 → 终端**（或按 `` Ctrl+` ``）
   - 确认提示符是 `PS D:\...\WebView2Lab>`。不是的话，点终端面板右上角 `+` 旁边的小箭头 → 选 **PowerShell**
4. 在终端里输入这一行，回车：

   ```
   dotnet new winforms
   ```

   几秒钟后终端显示"已成功创建模板"。左侧资源管理器里会出现这些文件：

   ```
   WebView2Lab/
   ├── Form1.cs                 ← 窗体的代码（我们主要改这个）
   ├── Form1.Designer.cs        ← 窗体上"放了哪些控件"
   ├── Program.cs               ← 程序入口（整套教程都不用改它）
   ├── WebView2Lab.csproj       ← 项目配置文件
   └── WebView2Lab.csproj.user  ← VS Code 自动生成的小文件，不用管
   ```

> **`dotnet new winforms` 做的事**，就是 Visual Studio 里"新建项目 → 选 Windows 窗体应用"做的事。
> 这里不存在"选错成 .NET Framework"的问题——这条命令生成的就是现代 .NET 的项目。

---

## 第 2 段：安装 WebView2 的包

WinForms 本身不认识 WebView2，得先装它的包。**只需做这一次。**

在终端里输入：

```
dotnet add package Microsoft.Web.WebView2 --version 1.0.4314.35
```

最后几行会出现 `Restored ...`（还原成功）。

然后点开 `WebView2Lab.csproj` 看一眼，里面应该**自动多出了一组** `PackageReference`：

```xml
  <ItemGroup>
    <PackageReference Include="Microsoft.Web.WebView2" Version="1.0.4314.35" />
  </ItemGroup>
```

这一行就是"装包"的全部结果，相当于 Visual Studio 里"管理 NuGet 程序包"点安装。

---

## 第 3 段：在项目配置里加一行

还是在这个 `WebView2Lab.csproj` 里。找到 `<ImplicitUsings>enable</ImplicitUsings>` 这一行，
在它**下面**加一行，加完后整个文件应该是这样：

```xml
<Project Sdk="Microsoft.NET.Sdk">

  <PropertyGroup>
    <OutputType>WinExe</OutputType>
    <TargetFramework>net10.0-windows</TargetFramework>
    <Nullable>enable</Nullable>
    <UseWindowsForms>true</UseWindowsForms>
    <ImplicitUsings>enable</ImplicitUsings>
    <!-- 把 WebView2 包自带的一条无关警告（MSB3277）降级成普通提示，让编译输出保持干净 -->
    <MSBuildWarningsAsMessages>MSB3277</MSBuildWarningsAsMessages>
  </PropertyGroup>

  <ItemGroup>
    <PackageReference Include="Microsoft.Web.WebView2" Version="1.0.4314.35" />
  </ItemGroup>

</Project>
```

**为什么要加**：不加也能用，但每次编译都会刷出十几行黄色的 `MSB3277` 警告，
是 WebView2 包里一个给 WPF 用的组件引起的，和我们写的 WinForms 程序无关。
加这一行以后，编译输出是干净的 **0 警告**，以后再出现警告就说明是你自己的代码问题，容易发现。

保存：**Ctrl+S**。
**顺手把自动保存打开**：菜单 **文件 → 自动保存**（让前面出现勾）。VS Code 默认不会自动保存，这一点和 Visual Studio 很不一样。

---

## 第 4 段：把 WebView2 放到窗体上

在 Visual Studio 里，这一步是"从工具箱把 WebView2 拖到窗体上，再把 Dock 改成 Fill"。
**拖控件本质上就是在 `Form1.Designer.cs` 里生成几行代码。** 在 VS Code 里我们直接写这几行。

点开 `Form1.Designer.cs`，**全部删掉**，换成下面的内容：

```csharp
#nullable disable

namespace WebView2Lab;

partial class Form1
{
    /// <summary>
    ///  Required designer variable.
    /// </summary>
    private System.ComponentModel.IContainer components = null;

    /// <summary>
    ///  Clean up any resources being used.
    /// </summary>
    /// <param name="disposing">true if managed resources should be disposed; otherwise, false.</param>
    protected override void Dispose(bool disposing)
    {
        if (disposing && (components != null))
        {
            components.Dispose();
        }
        base.Dispose(disposing);
    }

    #region Windows Form Designer generated code

    /// <summary>
    ///  Required method for Designer support - do not modify
    ///  the contents of this method with the code editor.
    /// </summary>
    private void InitializeComponent()
    {
        components = new System.ComponentModel.Container();

        webView = new Microsoft.Web.WebView2.WinForms.WebView2();
        ((System.ComponentModel.ISupportInitialize)webView).BeginInit();
        SuspendLayout();
        //
        // webView
        //
        webView.Dock = DockStyle.Fill;
        webView.Name = "webView";
        webView.TabIndex = 0;
        //
        // Form1
        //
        AutoScaleMode = AutoScaleMode.Font;
        ClientSize = new Size(1000, 680);
        Controls.Add(webView);
        Name = "Form1";
        StartPosition = FormStartPosition.CenterScreen;
        Text = "WebView2 练习";
        Load += Form1_Load;
        ((System.ComponentModel.ISupportInitialize)webView).EndInit();
        ResumeLayout(false);
    }

    #endregion

    private Microsoft.Web.WebView2.WinForms.WebView2 webView;
}
```

**整个文件你只需要看懂这 4 行**（其余都是 Visual Studio 设计器也会生成的固定写法）：

| 这一行 | 相当于在设计器里做了什么 |
|---|---|
| `webView = new Microsoft.Web.WebView2.WinForms.WebView2();` | 把一个 WebView2 控件"拖"出来 |
| `webView.Dock = DockStyle.Fill;` | 把它的 Dock 属性设成 Fill：**铺满整个窗口**，跟着窗口变大变小 |
| `Controls.Add(webView);` | 把它放到窗体上 |
| `Load += Form1_Load;` | **"窗体加载时，执行 `Form1_Load` 这个方法"**。这就是在 Visual Studio 里双击窗体会自动生成的那一行 |

最下面那行 `private ... WebView2 webView;` 是声明"窗体上有一个叫 `webView` 的控件"。
漏了它，`Form1.cs` 里写 `webView` 就会满屏报错。

> 第一行的 `#nullable disable` 是关掉这个文件的"可空检查"。文件名以 `.Designer.cs` 结尾时，
> 编译器对它的检查规则不一样，关掉可以避免莫名其妙的警告。Visual Studio 生成的设计器文件里也有这一句。

---

## 第 5 段：写 3 行代码，让它打开一个网页

点开 `Form1.cs`，在构造函数下面加上 `Form1_Load` 方法：

```csharp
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
```

**三个说明：**

- `async` / `await`：`EnsureCoreWebView2Async()` 这件事要等一会儿才完成。
  `await` 的意思是"在这儿等它完成，再往下走"。后面的步骤里你会反复见到这两个词。
- `object? sender` 里的问号照抄就行（表示"这个参数可能是空的"，是 C# 的一种写法，不加会有黄色警告）。
- 方法名 `Form1_Load` 必须和第 4 段里 `Load += Form1_Load;` 的名字**一模一样**。

保存（如果没开自动保存）。

---

## 第 6 段：运行

在终端里输入：

```
dotnet run
```

第一次会先编译（等 10～30 秒），然后弹出一个窗口：

- 刚出现时会**白一两秒**——WebView2 要在后台启动 Edge 内核，正常
- 然后显示出 bing 的页面。能滚动、能点链接
- **在窗口里按 F12**，会弹出开发者工具（和浏览器里的一模一样）

**做完实验记得关掉程序窗口**，终端才会回到可以输入命令的状态。

---

## 你应该看到的

```
窗口标题：WebView2 练习
窗口内容：bing 的网页（国内网络会自动跳到 cn.bing.com，正常）
终端输出：Build succeeded（生成成功）  0 Warning(s)  0 Error(s)
```

> 我在 2026-12-28 按上面的步骤实测：编译 0 警告 0 错误，窗口出现，bing 加载成功。

---

## 可选：配置 F5（带调试器运行）

`dotnet run` 已经够用了。如果你想用 F5（可以下断点、看 C# 日志），在项目文件夹里新建文件夹 `.vscode`，
在里面新建文件 `launch.json`，内容如下：

```json
{
    "version": "0.2.0",
    "configurations": [
        {
            "name": "WebView2Lab",
            "type": "dotnet",
            "request": "launch",
            "projectPath": "${workspaceFolder}/WebView2Lab.csproj"
        }
    ]
}
```

保存后按 **F5**，它会先编译再启动程序，停止用 **Shift+F5**。
这份配置的格式是照你电脑上 C# Dev Kit 扩展自带的模板写的，但我**没能替你实际按一次 F5**，
所以第一次用时请留意；如果不正常，继续用 `dotnet run` 就好，并告诉我你看到了什么。

---

## 验收清单

- [ ] 终端里 `dotnet build` 的输出是 **0 Warning(s) / 0 Error(s)**
- [ ] 运行后出现标题为「WebView2 练习」的窗口，里面显示了网页（不是一直白屏）
- [ ] 网页能滚动、能点链接
- [ ] 在窗口里按 F12 能弹出开发者工具
- [ ] 「文件 → 自动保存」前面有勾

---

## 卡住了看这里

| 现象 | 原因 | 怎么办 |
|---|---|---|
| 提示 `dotnet` 不是内部或外部命令 | 终端是在安装 .NET 之前打开的 | 关掉 VS Code 重新打开；仍不行说明没装 .NET 10 SDK |
| 终端里中文是乱码 | 用的是 Git Bash 而不是 PowerShell | 终端面板右上角 `+` 旁的小箭头 → PowerShell |
| 编译报 `error CS0234 ... 命名空间"Microsoft"中不存在类型或命名空间名"Web"` | WebView2 包没装成功 | 重新执行第 2 段的 `dotnet add package ...` |
| 编译报 `error CS0103 当前上下文中不存在名称 "webView"` | `Form1.Designer.cs` 最下面那行 `private ... WebView2 webView;` 漏了或敲错 | 对照快照 `01-热身A/Form1.Designer.cs` |
| 编译报 `error CS0123 ... Form1_Load 的重载与委托不匹配` | `Form1_Load` 的参数写错了 | 照抄：`(object? sender, EventArgs e)` |
| 编译报 `error CS1003` 或一堆分号、括号错误 | 敲代码时漏了符号 | 按终端里的行号去找 |
| 窗口出来了但一直白屏 | 漏了 `await webView.EnsureCoreWebView2Async();` | 确认它在 `Form1_Load` 的第一行 |
| 编译时刷出十几行黄色 `MSB3277` | 第 3 段那一行没加或没保存 | 检查 csproj |
| 明明改了代码，运行起来还是老样子 | 文件没保存 | Ctrl+S；并打开自动保存 |
| 改了代码，终端却没有反应 | 程序还在运行，终端被占着 | 关掉程序窗口，终端就回来了 |
| 按 F5 没反应或报错 | 调试配置问题 | 不影响后面的学习，用 `dotnet run` 即可；把报错发给我 |

---

## 这一步你学到了什么

1. **在 VS Code 里建 WinForms 项目的流程**：打开文件夹 → `dotnet new winforms` → `dotnet add package` → `dotnet run`。
2. **拖控件 = 设计器里的几行代码**。我们把 WebView2 铺满窗口，只用了 4 行关键的代码。
3. **WebView2 的初始化是异步的**：必须先 `await EnsureCoreWebView2Async()`，然后才能用它。
   这是整套教程里最重要的一条规矩之一。
4. **VS Code 不会自动保存**——这可能是你以后遇到的"改了没生效"的头号原因。

---

## 下一步

**`02-热身B-显示自己写的网页.md`**：把 bing 换成你自己写的一个网页文件。
