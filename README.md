# WinForms + WebView2 桥接练习（VS Code 版）

这套素材是给**"网页做界面、C# 干活"**这种桌面程序打的底子：窗口里铺满一个网页，网页和 C# 之间可以互相发消息。

这里给的是**参考代码、素材文件和分步教程**，不是现成的工程——项目由你自己在 VS Code 里建、代码自己敲一遍，
再自己运行、调试。这样你才是真的学会了。

---

## 想一步一步学：从这里开始

**打开 [`分步教程/00-从这里开始.md`](分步教程/00-从这里开始.md)。**

那一页会告诉你：现在站在哪、每次学什么、卡住了去哪查。整套教程 12 步，每一步只学一个新东西：

| 步 | 内容 | 用时 |
|---|---|---|
| 01～03 热身 A/B/C | 建项目、显示自己的网页、两个方向互发**文字** | 约 80 分钟 |
| 04～06 | 消息升级成**对象**（网页发、C# 读、C# 发） | 约 95 分钟 |
| 07～11 | 网页**提问并等回答**，然后把它做可靠：不认识要回答、失败有提示、超时会放弃、异常会兜住、桥独立成文件 | 约 170 分钟 |
| 12 | 回头读懂完整模板 | 约 45 分钟 |

> 之前为 Visual Studio 写的旧版教程原样保留在 `_旧版-VS教程/`，不再更新。

---

## 素材目录里有什么

```
练习1素材/
├── README.md                 ← 你正在看的这份：速查手册（建项目、原理、调试、练习）
├── 避坑指南.md                ← 各种坑和排查方法，出问题时来查
│
├── 分步教程/                   ← ★ 从 00-从这里开始.md 学起
│   ├── 00 ～ 12 的 .md 教程    每步都有"你应该看到 / 验收清单 / 卡住了看这里"
│   ├── 附录-概念小抄.md         一页速查 + 生命周期 / 异步 / 错误处理 / 泛型
│   └── 快照/                   每一步做完后的完整文件，用来和自己的文件对比
│
├── 最小骨架模板/               ← 干净的起点：WebView2 铺满 + Bootstrap 页面 + 能收消息的空桥
│                              （不想从头学、只想尽快开一个新项目时用它）
├── wwwroot/                   ← 成品网页：4 种用法 + 消息日志面板
│   ├── index.html
│   ├── css/app.css
│   ├── js/bridge.js           ★ 网页侧的桥：send / call / on / onTraffic
│   ├── js/app.js              页面交互逻辑
│   └── lib/                   Bootstrap 5.3.3（本地文件，断网也有样式）
│
├── 参考代码/                   ← 最终的 C# 实现：JsBridge.cs、MainForm.cs、MainForm.Designer.cs、Program.cs
│                              ⚠ 复制时复制这 4 个文件本身，不要把整个文件夹放进项目
│
├── _验证/                     ← 我编译和实测用的脚本与报告（VS Code 版在 _验证/VSCode版/）
└── _旧版-VS教程/               ← Visual Studio 版的旧教程（存档）
```

---

## 快速开始：把完整模板在 VS Code 里跑起来

（详细的逐行解释在 `分步教程/12-回头读懂完整模板.md`。）

1. 新建一个文件夹（例如 `WebView2Starter`），用 VS Code 打开它；终端用 PowerShell。
2. ```
   dotnet new winforms
   dotnet add package Microsoft.Web.WebView2 --version 1.0.4314.35
   ```
3. 删除自动生成的 `Form1.cs`、`Form1.Designer.cs`；把 `参考代码\` 里的 4 个文件复制进项目文件夹。
4. 把本素材的 `wwwroot` 整个文件夹复制进项目文件夹（和 `.csproj` 同一层）。
5. 在 `.csproj` 里加两处（原因见教程 01、02 步）：

   ```xml
   <MSBuildWarningsAsMessages>MSB3277</MSBuildWarningsAsMessages>     <!-- 加在 <PropertyGroup> 里 -->
   <ItemGroup>
     <None Update="wwwroot\**\*" CopyToOutputDirectory="PreserveNewest" />   <!-- 加在 </Project> 前 -->
   </ItemGroup>
   ```

6. `dotnet run`。

### 验收清单

- [ ] 窗口标题是「WinForms + WebView2 桥接练习」，页面右上角有绿色的「桥接已连接」徽章
- [ ] 点「发送 ping」→ 窗口标题末尾变成「已收到 1 条 ping，最后一条：你好，C#！」
- [ ] 点「让 C# 弹出文件夹选择框」→ 弹出 Windows 的对话框 → 选一个文件夹 → 页面显示完整路径
- [ ] 点「获取系统信息」→ 表格出现 9 行
- [ ] 时钟每秒跳一次；关掉页面上的开关 → 时钟停住
- [ ] 拖动窗口边框 → 「窗体内容区尺寸」跟着变
- [ ] 底部「消息日志」里能看到两个方向的原始消息
- [ ] 在窗口里按 F12 → 弹出开发者工具
- [ ] 启动时日志里有一条 `appReady`

> 2026-12-28 在本机实测：编译 0 警告 0 错误；第 1、2、4 条和消息日志、`appReady` 由自动程序验证通过。
> 「选择文件夹」「拖动窗口」「开关时钟」需要人手操作，没有自动验证。

---

## 桥接的原理（看懂这一节就算学会了）

两个方向、三种用法，只有这么多东西：

```
        ┌──────────────────────────────┐          ┌──────────────────────────┐
        │  网页 (HTML/CSS/JS)          │          │  C# (WinForms)           │
        │  https://app.local/          │          │  MainForm + JsBridge     │
        └──────────────────────────────┘          └──────────────────────────┘

  ① 通知    Bridge.send(type, payload)  ────────►  WebMessageReceived → 找到处理方法 → 执行
     不等回复  （消息里没有 id，所以不回话）

  ② 提问    await Bridge.call(type, payload) ──►  同上，但消息里带 id
     等回答   ◄────── Promise 的 resolve ────────  执行完自动回 { id, ok, data }
                                                  失败也回     { id, ok:false, error }

  ③ 推送    Bridge.on(type, 处理函数)  ◄────────  JsBridge.Send(type, data)
     不用先问 ◄────────────────────────────────    C# 想什么时候发就什么时候发
```

**消息的形状**（两种，都是"信封 + `data` 里装货"）：

```json
// 网页 → C#：提问（call，等回答）。通知（send）和它一样，只是没有 id
{ "id": "req-3", "type": "selectFolder", "payload": { "title": "..." } }

// C# → 网页：回答
{ "id": "req-3", "kind": "reply", "ok": true,  "data": { "cancelled": false, "path": "D:\\..." }, "error": null }
{ "id": "req-3", "kind": "reply", "ok": false, "data": null, "error": "C# 侧没有注册名为 … 的命令" }

// C# → 网页：主动推送（网页用 Bridge.on("clock", ...) 收）
{ "kind": "push", "type": "clock", "data": { "time": "21:27:44", "counter": 7 } }
```

**三条记住就够的规则：**

1. **`type` 是两个方向唯一要对齐的东西**，必须一字不差、区分大小写。
2. **有 `id` 就必须回答**（成功、失败都要回）；没有 `id` 只是通知。
3. **`payload` 永远传对象**（`{enabled: true}` 而不是直接传 `true`），以后加参数不用改协议。
   C# 那边取字段用 `TryGetProperty` 或 `GetString / GetBool`，别链式 `GetProperty`。

### 为什么不直接 `file://` 加载 HTML？

`webView.Source = new Uri("file:///D:/.../index.html")` 看起来更简单，但会踩一堆坑：
`fetch` 会被拦、ES 模块加载不了、部分 CSS 受限、开发者工具里一堆安全错误。新手很容易误判成"桥坏了"。

所以模板用的是 **`SetVirtualHostNameToFolderMapping`**，把 `wwwroot` 目录挂成虚拟域名 `https://app.local/`。
网页在它眼里就是一个"正经网站"，相对路径、fetch、模块全都正常，而且不需要起服务器。

### C# 这边为什么这么设计

- `JsBridge` 只管通信（解析、路由、回包、兜异常），`MainForm` 只管业务（各个命令的实现）。
  以后加功能，就是"`RegisterHandlers` 里加一行 + 写一个方法"，不用碰通信代码。
- `JsBridge` 里的 `catch` 是整套模板最重要的几行：处理方法抛异常时，程序**不会崩**，
  网页的 `await` 也不会永远卡住，而是收到一个 `ok:false` 的回复，网页直接抛出带原因的错误。
  （不这么做的话，异常会被 WebView2 悄悄吞掉，两边都看不到任何线索——教程 04 步有实验。）

---

## 调试技巧（VS Code 版）

| 想看什么 | 怎么做 |
|---|---|
| 网页侧的报错、`console.log` | 在**程序窗口**里按 **F12** → Console |
| 网页 DOM、样式为什么不对 | F12 → Elements，和调网页一模一样 |
| 某个文件有没有加载到 | F12 → Network，看状态码是不是 200 |
| C# 到底收到了什么 | **抬头看窗口标题**（教程里每一步都把收到的内容写在标题上）；成品模板点「发送 ping」也会改标题 |
| 两边收发的原始消息 | 页面底部的**消息日志面板**（蓝色发出、绿色收到）；或者 F12 → Console 里输入 `pending` 看还有哪些请求没等到回答 |
| 不点按钮，直接给 C# 发一条消息 | F12 → Console 里输入 `window.chrome.webview.postMessage({ type: 'greet', payload: { text: '测试' } })` |
| C# 侧的收发日志 | 用 **F5**（带调试器）启动，在**调试控制台**（Ctrl+Shift+Y）里看 `[桥]` 开头的行。`dotnet run` 运行时看不到日志 |
| 编译错误在哪一行 | 看终端输出：`Form1.cs(23,30): error CS0103: …` 表示第 23 行第 30 列 |
| 我的文件和教程哪里不一样 | `code --diff 我的文件 快照文件`（见 `分步教程/快照/README.md`） |

**一条经验：先看窗口标题和消息日志，再下断点。** 九成的桥接问题在这两处一眼就能看出来。

---

## 练习题（由易到难）

建议在 `WebView2Lab`（你按教程做出来的项目）上做。

### 练习 1：加一个新命令（练"命令表"）

给页面加一个按钮「问 C#：今天星期几？」，点了以后让 C# 回答星期几。
提示：改 3 个地方——C# 的 `switch` 里加一个 `case "getWeekDay"`、在页面里加按钮、
页面脚本里 `await Bridge.call('getWeekDay')`。别忘了把 `default` 里那句"目前支持：…"也更新一下。

### 练习 2：让 C# 读写本地文件（练"payload 传值 + 两个命令配合"）

网页上一个文本框 + 两个按钮：

- 「保存到桌面」→ 把文本框内容发给 C#，C# 用 `File.WriteAllText` 存到桌面的 `bridge-test.txt`
- 「从桌面读取」→ C# 用 `File.ReadAllText` 读回来，把内容作为 `data` 交给网页填进文本框

提示：用 `Environment.GetFolderPath(Environment.SpecialFolder.Desktop)` 拿桌面路径。
这个练习最能体现"为什么要在 WinForms 里嵌网页"——网页受浏览器沙箱限制读写不了任意本地文件，而 C# 可以。
**安全性由你来把关**：这个练习里文件名是 C# 写死的；如果你以后让网页传文件名，一定要在 C# 里校验它。

### 练习 3：C# 推送驱动网页弹提示（练"反向推送 + Bootstrap 组件"）

让 C# 在窗口大小改变时推一条 `{ type: "windowSize", data: { width, height } }`，
网页用 `Bridge.on('windowSize', ...)` 收到后，在页面上显示当前尺寸。
提示：在 `Form1.Designer.cs` 里给窗体多接一个事件 `Resize += Form1_Resize;`，然后写 `Form1_Resize` 方法；
参考模板的 `MainForm.OnResize` 做的就是这件事（它的注释里还说明了为什么要"节流"）。

做完这三道，你就可以开始做自己的小工具了。

---

## 验证情况

分步教程里的每一行代码都在本机用 `dotnet build` / `dotnet run` 编译并实际运行过，由自动程序点按钮、读窗口标题和页面文字来检查。
**18 个场景、148 项检查全部通过**，其中包括教程里那些"故意做错"的实验，以及成品模板和最小骨架模板。
详见 [`_验证/VSCode版/验证报告.md`](_验证/VSCode版/验证报告.md)，里面也如实列出了**没能验证到的部分**
（主要是 VS Code 里按 F5 调试这一项，以及需要人手操作的几处）。

---

## 最后：这套模板的边界

- 它是**学习用**的模板，代码优先可读，没做多页面导航、资源打包、版本管理。
- 要发布给别人用时：`wwwroot` 必须跟着 exe 走，而且**对方的电脑上也要有 WebView2 运行时**（Win11 自带；Win10 可能要手动装）。
  见 `避坑指南.md` 第七节。
- 遇到问题先查 `避坑指南.md`，按"症状 → 原因 → 怎么办"排查。
