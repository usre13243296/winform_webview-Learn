# 快照说明

这里放的是**每一步做完之后的完整文件**。教程里说的"和快照对比"，指的就是这个文件夹。

## 怎么用

你某一步跑不通、又对着教程找不出差别的时候：

**方法一（最简单）**：在 VS Code 的终端里输入，把路径换成你的：

```
code --diff "D:\你的项目\Form1.cs" "D:\soft\mysoft\code\练习\vsstudio\WinForms练习\练习1素材\分步教程\快照\05-C#学会读对象\Form1.cs"
```

**方法二**：在左侧资源管理器里右键你的文件 → **选择以进行比较**，再右键快照文件 → **与选定内容比较**。

两种方法都会并排显示两个文件，**不同的地方高亮**。

## 每个文件夹里有什么

| 文件夹 | 这一步做完后，改动过的文件 |
|---|---|
| `01-热身A` | `WebView2Lab.csproj`、`Form1.cs`、`Form1.Designer.cs`、`Program.cs`、`.vscode/launch.json`（可选的 F5 配置） |
| `02-热身B` | `WebView2Lab.csproj`、`Form1.cs`、`wwwroot/index.html` |
| `03-热身C` | `Form1.cs`、`wwwroot/index.html` |
| `04-网页改发对象` | `Form1.cs`、`wwwroot/index.html` |
| `05-C#学会读对象` | `Form1.cs` |
| `06-C#也发对象` | `Form1.cs`、`wwwroot/index.html` |
| `07-网页提问并等待` | `Form1.cs`、`wwwroot/index.html` |
| `08-命令表` | `Form1.cs` |
| `09-失败和超时` | `wwwroot/index.html` |
| `10-兜住C#的异常` | `Form1.cs` |
| `11-bridge-lite` | `Form1.cs`、`wwwroot/index.html`、`wwwroot/js/bridge-lite.js` |

**没列出来的文件，说明那一步没有改动它。** 要找某个文件在"第 N 步时"的样子，
就往前找最近一个包含它的文件夹。例如第 07 步的 `Form1.cs` 就是 `07-网页提问并等待/Form1.cs`；
第 05 步的 `index.html` 和第 04 步一样，所以看 `04-网页改发对象/wwwroot/index.html`。

## 两个说明

- 快照里**没有** `wwwroot/lib/bootstrap.min.css`（它从第 02 步起就没变过，而且在素材的 `wwwroot\lib` 里有一份）。
  如果想把某个快照直接跑起来，把 `练习1素材\wwwroot\lib` 复制到它的 `wwwroot\lib` 下即可。
- 如果你用 VS Code 打开了这个"快照"文件夹本身，C# Dev Kit 可能会在 `01-热身A`、`02-热身B` 里
  自动生成 `bin`、`obj` 两个文件夹。它们是编译产物，**可以随时删掉**，不影响任何东西。
