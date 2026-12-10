# RefactorTrainer

[English](README.md) | [한국어](README.ko.md) | **简体中文** | [日本語](README.ja.md)

**一款 Windows 练习应用：亲手重构游戏客户端代码，然后由 AI 评分、讲解并给出参考答案。**
默认是 Unity C#；通过出题包，也可以出 axmol C++、Python 等其他语言的题目。

![做题并获得 AI 评分的界面](docs/images/main-en.png)

## 特点

- **AI 出题** — 以《重构（第2版）》的 66 种手法或你添加的出题包为依据，生成原始代码、说明、评分标准和答案。
- **AI 评分与讲解** — 给出分数（0〜100）、做得好的地方、不足之处，以及手法的动机和步骤。改变了行为的提交不会超过 40 分。
- **与 AI 讨论并修改参考答案** — 指出的问题成立时，修改后的答案会立即保存。
- **无需 API 密钥** — 直接使用这台电脑上已登录的 Claude Code（Claude 订阅）或 Codex（ChatGPT 订阅）CLI。
- **22 道内置题目** — 优化、可读性、架构、安全性、数据结构。也可以不用 AI，用基于规则的评估即时评分。
- **4 种语言** — English（默认）、한국어、简体中文、日本語。AI 也会用你选择的语言回答。

## 快速开始

准备
- Windows、[.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0)
- 要使用 AI 功能，请安装并登录 [Claude Code](https://docs.claude.com/en/docs/claude-code) 或 [Codex CLI](https://github.com/openai/codex)

```powershell
git clone https://github.com/dlstjd0237/refactorlab.git
cd refactorlab
dotnet run --project src/RefactorTrainer.App -c Release
```

> 首次启动是英语界面。请在右上角 ⚙ → **Language** 中切换为简体中文。

<details>
<summary>打包成无需安装 .NET 即可运行的单个 exe</summary>

```powershell
dotnet publish src/RefactorTrainer.App -c Release -r win-x64 --self-contained true `
  -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -p:EnableCompressionInSingleFile=true `
  -o publish/standalone
```

</details>

## 使用方法

1. **选题** — 在左侧列表中选择内置题目，或在左下角 **AI 出题** 中选择出题包、手法和难度，然后点击 **生成题目**（1〜3 分钟）。
2. **重构** — 在中间右侧的编辑器中修改原始代码。**Ctrl+Space** 自动补全。
3. **AI 评分 · 讲解** — 右侧依次显示分数 → 讲解 → 评分标准 → 参考答案。
4. **与 AI 讨论参考答案** — 觉得参考答案有问题时，在下方输入框中写下来。AI 认为你说得对就会修改并保存，否则会说明理由。

| 讲解 · 参考答案 · 讨论 | 设置 ⚙ |
|---|---|
| ![讲解与参考答案](docs/images/solution-en.png) | ![设置窗口](docs/images/settings-en.png) |

> 切换题目时，正在写的代码会按题目分别保留（关闭应用后消失）。在评分或讨论过程中切换题目，该请求会停止。

## 添加出题包

用 **出题包** 扩展 AI 出题的依据：一个文件夹放一个 `PACK.md` 即可（与 Claude Code 技能的 `SKILL.md` 思路相同）。

```
%APPDATA%\RefactorTrainer\packs\
  solid\PACK.md
  clean-code-cpp\PACK.md
```

```markdown
---
name: 代码整洁之道 C++
language: cpp
context: axmol 移动游戏客户端
---
第一个标题之前的内容是给 AI 的通用指示
（要出什么样的代码、扣分标准等）。

## 函数要短小
用这个条目出题时 AI 参考的说明。

## 表达意图的命名
...
```

| 头部字段 | 含义 | 留空时 |
|---|---|---|
| `name` | 列表中显示的名称 | 文件夹名 |
| `description` | 模式说明 | 无 |
| `id` | 用于题目 Id 和文件名的英文 id | 文件夹名 |
| `language` | 题目代码的语言：`csharp`、`cpp`、`python`、`java`、`javascript`、`lua` 等 | C# |
| `context` | 代码所属领域，例如 `axmol 移动游戏客户端` | C# 为 Unity 游戏客户端，其他为游戏客户端 |

- **正文**：一个 `##` 标题就是一个出题条目。要分组时，用 `##` 作组名、`###` 作条目。指示和条目说明会用于出题、评分和参考答案讨论。
- **开始**：⚙ → 出题包文件夹 → **创建示例包**，会用你选择的语言生成[示例包](docs/sample-pack/solid/PACK.md)。
- **修改之后**：点击 AI 出题栏的 ↻ 重新读取。读取失败的出题包会在下方状态栏显示原因。
- **其他语言**：出题、评分和讨论都会使用该语言。编辑器只对 C#、C++、Java、JavaScript/TypeScript、Python 着色，C# 关键字和 Unity API 补全只在 C# 题目中出现。
- 删除出题包后，已生成的题目仍会保留，并保持生成时的语言。

## 更多说明

<details>
<summary><b>评分方式</b>：AI 评分与基于规则的评估</summary>

- **AI 评分 · 讲解**：必须对原始代码做出修改才能提交。它能结合上下文理解自由的重构，并指出回归和取舍，但同一份提交的分数可能相差几分，每次评分需要 20〜60 秒。
- **基于规则评估**：仅限内置题目。用正则规则即时评分。快速且结果固定，但只检查固定的要点，意图相同而写法不同时可能漏判。
- **参考答案**：评分成功后才能打开（先自己做）。内置题目已有答案，AI 只负责评分和讲解。

</details>

<details>
<summary><b>设置项</b></summary>

- **语言**：English（默认）、한국어、简体中文、日本語。应用于界面、内置题目和 AI 回答，切换后应用会重启。
- **AI**：Claude Code / Codex，登录状态，[打开登录窗口]
- **模型 · Effort（思考强度）**：从已登录的 CLI 读取模型列表和每个模型的 effort 档位（low〜max）。留空则使用 CLI 默认值。越高越细致，但越慢。
- **主题**：跟随 Windows 设置 / 浅色 / 深色
- **题目保存文件夹**、**出题包文件夹**：打开文件夹

</details>

<details>
<summary><b>保存位置 · 删除题目 · 恢复参考答案</b></summary>

| 内容 | 位置 |
|---|---|
| 设置 | `%APPDATA%\RefactorTrainer\settings.json` |
| AI 生成的题目 | `%APPDATA%\RefactorTrainer\challenges\<出题包 id>-<日期>.json`（《重构（第2版）》为 `r2-<日期>.json`） |
| 修改过的内置题目参考答案 | 同一文件夹中相同 Id 的 JSON，下次启动起使用该答案 |
| 出题包 | `%APPDATA%\RefactorTrainer\packs\<文件夹>\PACK.md` |

- 把自己编写的 `*.json` 放进题目保存文件夹也会一并读取。格式：[`docs/sample-challenge.json`](docs/sample-challenge.json)（`rules[].kind` = `addGoodPattern` · `removeAntiPattern` · `replace`）
- 有保存文件的题目，标题旁会显示 🗑 按钮：AI 生成的题目为 **删除此题目**，内置题目为 **恢复原始参考答案**（会弹出确认窗口）。

</details>

<details>
<summary><b>22 道内置题目</b>（5 种模式）</summary>

| 模式 | 题目 | 难度 |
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

</details>

<details>
<summary><b>开发者</b>：项目结构 · 自检</summary>

| 项目 | 作用 |
|---|---|
| `RefactorTrainer.Core` | 题目数据与保存、基于规则的评估器、AI 出题·评分·参考答案讨论（`AiTrainer`）、《重构（第2版）》目录、出题包（`TrainingPacks`）、设置。不依赖 WPF。 |
| `RefactorTrainer.App` | WPF 桌面 UI（MVVM、[WPF-UI](https://github.com/lepoco/wpfui) Fluent 主题、[MdXaml](https://github.com/whistyun/MdXaml) Markdown、[AvalonEdit](https://github.com/icsharpcode/AvalonEdit) 编辑器）。 |
| `RefactorTrainer.SelfTest` | 检查内置题目的规则，并用模拟的 AI 回答检查出题、评分、参考答案修改、保存，以及出题包读取和提示词。 |
| `external/AgentCli.Extensions.AI` | 把已登录的 Claude Code 和 Codex CLI 当作 `IChatClient` 使用的库（含源码，MIT）。 |

```powershell
# 规则完整性 + AI 出题、评分、保存检查（不调用 AI）
dotnet run --project src/RefactorTrainer.SelfTest

# 应用启动检查（构建并渲染窗口后立即退出，exit 0 表示正常）
dotnet run --project src/RefactorTrainer.App -- --smoke
```

</details>

## 许可证

[MIT](LICENSE) © 2026 dlstjd0237。附带的 `external/AgentCli.Extensions.AI` 也采用 MIT 许可证。
