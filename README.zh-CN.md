# RefactorTrainer — 面向 Unity/axmol 开发者的重构训练器

[English](README.md) | [한국어](README.ko.md) | **简体中文** | [日本語](README.ja.md)

一款桌面练习应用，帮助游戏客户端开发者（Unity C# / axmol C++）提升**性能优化**与**代码可读性和结构**方面的能力。

> 应用支持 **English、한국어、简体中文和日本語**（设置 ⚙ → 语言，默认英语）。AI 会用你选择的语言出题、评分和反馈。

使用流程：

1. 选择题目：内置题目（优化 / 可读性 / 架构 / 安全性 / 数据结构），或者**由 AI 根据《重构（第2版）》或你添加的训练包新出的题目**
2. 阅读原始代码，在右侧编辑器中**亲手重构**
3. 获得 **AI 评分和反馈**：先看分数，再看讲解，最后是参考答案
4. 如果参考答案看起来有问题，**和 AI 讨论**并修正它（修正后的答案会立即保存）

AI 直接调用你电脑上已登录的 **Claude Code**（Claude 订阅）或 **Codex**（ChatGPT 订阅）CLI，无需 API 密钥。

---

## 快速开始

环境要求：Windows、.NET 8 SDK。如需使用 AI 功能，请安装并登录 [Claude Code](https://docs.claude.com/en/docs/claude-code) 或 [Codex CLI](https://github.com/openai/codex)。

```powershell
git clone https://github.com/dlstjd0237/refactorlab.git
cd refactorlab
dotnet run --project src/RefactorTrainer.App -c Release
```

构建单个自包含 exe（无需安装 .NET 即可运行）：

```powershell
dotnet publish src/RefactorTrainer.App -c Release -r win-x64 --self-contained true `
  -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -p:EnableCompressionInSingleFile=true `
  -o publish/standalone
```

---

## 使用方法

### 界面布局

| 区域 | 内容 |
|---|---|
| 左侧 | 模式、难度筛选、题目列表；底部是 **AI 出题器** |
| 中间 | 题目说明、原始代码（只读）和你的重构（可编辑）、操作按钮 |
| 右侧 | 结果：AI 分数 → 规则分数 → 讲解和评分标准 → 参考答案 → 参考答案对话 |
| 底部 | 进度，以及当前使用的 AI、模型和登录状态 |

切换题目时，每道题的未完成代码都会保留（关闭应用后丢失）。在评分或对话过程中切换题目会取消该请求。

### AI 出题

在左下角选择训练包（默认：《重构（第2版）》）、重构手法（内置训练包为第 6–12 章目录中的 66 种手法，或随机）和难度，然后点击**生成**（1–3 分钟）。
AI 会编写原始 Unity C# 代码、题目说明、评分标准以及**它自己的参考答案**，并保存到
`%APPDATA%\RefactorTrainer\challenges\<pack id>-<date>.json`（内置训练包为 `r2-<date>.json`）。题目会出现在模式“<训练包名称> (AI)”下。

### 添加训练包（类似技能）

你可以用**训练包**添加自己的 AI 出题标准。《重构（第2版）》是内置的；每个额外的训练包就是一个文件夹加一个 `PACK.md`，思路与 Claude Code 技能的 `SKILL.md` 相同。

```
%APPDATA%\RefactorTrainer\packs\
  solid\PACK.md
  clean-code\PACK.md
```

```markdown
---
name: SOLID 原则
description: 围绕 SOLID 五大面向对象设计原则出题。
id: solid
---
第一个标题之前的内容是给 AI 的通用指引
（要写什么样的代码、哪些地方要扣分等）。

## 单一职责原则 (SRP)
AI 针对此条目出题时参考的说明。

## 开闭原则 (OCP)
...
```

- Front matter：`name` 显示在列表中，`description` 是模式说明（可选），`id` 用于题目 id 和文件名（可选；默认为文件夹名）。
- `language` 是题目代码的语言（`csharp`、`cpp`、`python`、`java`、`javascript`、`lua` 等；可选，默认 C#），`context` 是代码所在的领域（例如 `axmol 移动游戏客户端`；可选，C# 默认为 Unity 游戏客户端）。出题、评分和参考答案对话都会使用该语言，编辑器为 C#、C++、Java、JavaScript/TypeScript 和 Python 提供语法高亮（其他语言不着色）。
- 每个 `##` 标题是一个出题条目。如需分组，用 `##` 写分组名，用 `###` 写条目。
- 指引和条目说明会在 AI 出题、评分和讨论参考答案时一并发送。
- 在设置（⚙）→ **训练包文件夹**中可以打开该文件夹，或点击**创建示例训练包**，按所选语言生成类似 [`docs/sample-pack/solid/PACK.md`](docs/sample-pack/solid/PACK.md) 的示例。
- 编辑训练包后，点击出题面板中的 ↻ 重新加载。加载失败的训练包会在状态栏中显示原因。
- 生成的题目会保留在模式“<训练包名称> (AI)”下，即使之后删除了训练包也一样。每道题保持生成时的语言。
- 代码以 Unity C# 为准（编辑器和评分提示词都基于 C#）。

### 评分、讲解与参考答案

- **AI 评分与讲解**：必须修改过代码才能提交。你会得到分数（0–100）、做得好的地方、不足之处、讲解（该手法的动机和步骤）以及评分标准，随后打开参考答案。改变了行为的提交最高不超过 40 分。
- **基于规则的检查**：仅限内置题目。用正则规则即时评分，无需 AI（同样要求代码相对原始版本有改动）。
- **参考答案**：只有在评分成功后才会打开，让你先自己尝试。
- 内置题目已有答案，因此 AI 只负责评分和讲解。

### 参考答案对话

在参考答案下方的输入框中写下你认为有问题的地方，AI 会进行审查。如果你是对的，它会把修正后的代码应用到参考答案并保存；如果不对，它会解释原因并保持答案不变。
AI 展示的示例代码只保留在对话中；只有它单独标记的完整解答才会替换参考答案。
如果你修正了内置题目的参考答案，保存文件夹中会生成一个相同 id 的 JSON 文件，此后都会使用它。

### 删除题目与恢复参考答案

有已保存文件的题目会在标题旁显示 🗑 按钮：AI 生成的题目为**删除题目**，内置题目为**恢复原始参考答案**（会弹出确认对话框）。

### 设置（⚙）

- **语言**：English（默认）、한국어、简体中文、日本語。作用于界面、内置题目和 AI 的回答；切换后应用会重启。
- **AI**：Claude Code / Codex、登录状态、[打开登录窗口]
- **模型与 effort**：从已登录的 CLI 读取模型列表和各模型的 effort 等级（low 到 max）。留空则使用 CLI 默认值。effort 越高越细致，但速度越慢。
- **主题**：跟随 Windows / 浅色 / 深色
- **题目文件夹**：AI 生成的题目和修正后的参考答案。放入其中的任何 `*.json` 也会被加载（schema：[`docs/sample-challenge.json`](docs/sample-challenge.json)，`rules[].kind` = `addGoodPattern` · `removeAntiPattern` · `replace`）。
- **训练包文件夹**：见上文。

设置保存在 `%APPDATA%\RefactorTrainer\settings.json`。

### 代码编辑器

基于 [AvalonEdit](https://github.com/icsharpcode/AvalonEdit)：C# 语法高亮（VS Code Dark+/Light+ 配色）、行号、自动补全（输入时自动弹出或按 **Ctrl+Space**：C# 关键字、Unity API 以及当前代码中的标识符）。

---

## 内置挑战（5 种模式，22 道题）

| 模式 | 挑战 | 难度 |
|---|---|---|
| 优化 | 在 Update 中每帧调用 GetComponent | Easy |
| 优化 | 用 .tag == 字符串比较标签 → CompareTag | Easy |
| 优化 | 在 Update 中每帧分配内存（new/LINQ/Distance） | Medium |
| 优化 | 在循环中用 += 拼接字符串 → StringBuilder | Medium |
| 优化 | 每颗子弹都 Instantiate/Destroy → 对象池 | Hard |
| 可读性 | 深层嵌套的 if → 卫语句 | Easy |
| 可读性 | 无意义的命名 + 魔法数字 | Easy |
| 可读性 | 用 if 返回 true/false → 直接返回表达式 | Easy |
| 可读性 | 一个方法做太多事 → 拆分方法 | Medium |
| 可读性 | 含糊的命名 + 解释性注释 → 自解释的命名 | Medium |
| 架构 | 一个类同时处理状态、存档和 UI（SRP） | Medium |
| 架构 | enum switch 分支 → 多态 | Medium |
| 架构 | FindObjectOfType → [SerializeField] 注入 | Medium |
| 架构 | 直接调用其他系统（紧耦合）→ C# 事件 | Hard |
| 架构 | 直接 new 具体类 → 依赖接口（DI） | Hard |
| 安全性 | 直接使用可能为 null 的参数 → null 守卫 | Easy |
| 安全性 | 没有零值检查的除法 + 整数除法 | Easy |
| 安全性 | float 用 == 精确比较 → 近似比较 | Easy |
| 安全性 | 在 foreach 中从集合移除元素 → 安全移除 | Medium |
| 数据结构 | 循环中使用 List.Contains → HashSet | Medium |
| 数据结构 | 在列表中线性查找 → Dictionary 查询 | Medium |
| 数据结构 | 非泛型 ArrayList（装箱）→ 泛型集合 | Medium |

---

## 项目结构

| 项目 | 职责 |
|---|---|
| `RefactorTrainer.Core` | 挑战数据与存储、基于规则的评估器、AI 出题、评分和参考答案对话（`AiTrainer`）、《重构（第2版）》目录、训练包（`TrainingPacks`）、设置。不依赖 WPF。 |
| `RefactorTrainer.App` | WPF 桌面 UI（MVVM、[WPF-UI](https://github.com/lepoco/wpfui) Fluent 主题、[MdXaml](https://github.com/whistyun/MdXaml) Markdown 渲染）。 |
| `RefactorTrainer.SelfTest` | 检查内置挑战的规则，并用模拟的 AI 回答检查出题、评分、参考答案修正、保存，以及训练包的加载和提示词。 |
| `external/AgentCli.Extensions.AI` | 将已登录的 Claude Code 和 Codex CLI 作为 `IChatClient` 使用的库（包含源码，MIT）。 |

### 自检

```powershell
# Rule integrity + AI generation, grading and saving checks (no AI calls)
dotnet run --project src/RefactorTrainer.SelfTest

# App startup check (builds and renders the window, then exits; exit code 0 means OK)
dotnet run --project src/RefactorTrainer.App -- --smoke
```

---

## 关于评分

- **基于规则**的检查快速且结果确定，但只关注固定的检查点。它们是正则启发式规则，因此同样的思路换一种写法可能会被漏判。
- **AI 评分**能结合上下文理解自由形式的重构，并指出回归问题和取舍，但同一份提交的分数可能相差几分，且每次评分需要 20–60 秒。
- 两者结合，你就能同时获得一份客观的检查清单和一次专家评审。

---

## 许可证

[MIT](LICENSE) © 2026 dlstjd0237。随附的 `external/AgentCli.Extensions.AI` 同样采用 MIT 许可证。
