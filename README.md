# RefactorTrainer

**English** | [한국어](README.ko.md) | [简体中文](README.zh-CN.md) | [日本語](README.ja.md)

**A Windows practice app: refactor game client code yourself, then get AI grading, feedback and a model answer.**
Unity C# by default; training packs let you practice in other languages too, such as axmol C++ or Python.

![Solving a problem and getting AI grading](docs/images/main-en.png)

## Features

- **The AI writes problems** from the 66 techniques of *Refactoring, 2nd Edition* or from training packs you add: original code, description, rubric and its own answer.
- **The AI grades and explains**: a score (0–100), what you did well, what is missing, and the motivation and steps of the technique. A submission that changes behavior scores no more than 40.
- **Fix the model answer by talking to the AI**: if your point is right, the fixed answer is saved right away.
- **No API key**: it uses the Claude Code (Claude subscription) or Codex (ChatGPT subscription) CLI you are already signed in to.
- **22 built-in problems** on optimization, readability, architecture, safety and data structures, with an instant rule-based check that needs no AI.
- **4 languages**: English (default), 한국어, 简体中文, 日本語. The AI answers in the language you pick.

## Quick start

Requirements
- Windows, [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0)
- For the AI features, install and sign in to [Claude Code](https://docs.claude.com/en/docs/claude-code) or the [Codex CLI](https://github.com/openai/codex)

```powershell
git clone https://github.com/dlstjd0237/refactorlab.git
cd refactorlab
dotnet run --project src/RefactorTrainer.App -c Release
```

<details>
<summary>Build a single exe that runs without .NET installed</summary>

```powershell
dotnet publish src/RefactorTrainer.App -c Release -r win-x64 --self-contained true `
  -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -p:EnableCompressionInSingleFile=true `
  -o publish/standalone
```

</details>

## How to use

1. **Pick a problem**: choose a built-in one from the list on the left, or under **AI problems** at the bottom left pick a pack, technique and difficulty and press **Generate** (1–3 minutes).
2. **Refactor**: edit the original code in the editor in the middle right. **Ctrl+Space** for completion.
3. **AI grading · Review**: the right panel shows the score → review → rubric → model solution in order.
4. **Discuss the model solution**: if it looks wrong, type your point in the box below it. If the AI agrees, it fixes and saves it; if not, it explains why.

| Review · model solution · discussion | Settings ⚙ |
|---|---|
| ![Review and model solution](docs/images/solution-en.png) | ![Settings window](docs/images/settings-en.png) |

> Your work in progress is kept per problem when you switch problems (it is lost when the app closes). Switching problems during grading or a discussion stops that request.

## Adding training packs

Add your own criteria for AI problems as **training packs**: one folder with one `PACK.md`, the same idea as a Claude Code skill's `SKILL.md`.

```
%APPDATA%\RefactorTrainer\packs\
  solid\PACK.md
  clean-code-cpp\PACK.md
```

```markdown
---
name: Clean Code C++
language: cpp
context: axmol mobile game client
---
Everything before the first heading is shared guidance for the AI
(what kind of code to write, what to take points off for, and so on).

## Keep functions small
Notes the AI uses when writing a problem for this item.

## Names that reveal intent
...
```

| Front matter | Meaning | If empty |
|---|---|---|
| `name` | Name shown in the list | Folder name |
| `description` | Mode description | None |
| `id` | Id used in problem ids and file names | Folder name |
| `language` | Language of the problem code: `csharp`, `cpp`, `python`, `java`, `javascript`, `lua`, … | C# |
| `context` | Where the code comes from, e.g. `axmol mobile game client` | Unity game client for C#, game client otherwise |

- **Body**: each `##` heading is one item to write problems for. To group items, use `##` for group names and `###` for items. The guidance and item notes are used for generating, grading and discussing.
- **Getting started**: Settings ⚙ → Problem pack folder → **Create sample pack** creates a [sample pack](docs/sample-pack/solid/PACK.md) in your language.
- **After editing**: press ↻ in the AI problems panel to reload. Packs that fail to load are reported, with the reason, in the status bar.
- **Other languages**: generating, grading and discussing happen in that language. The editor colors C#, C++, Java, JavaScript/TypeScript and Python; C# keyword and Unity API completion appears only for C# problems.
- Problems you generated stay even if you delete the pack, in the language they were generated in.

## More details

<details>
<summary><b>How grading works</b>: AI grading and the rule-based check</summary>

- **AI grading · Review**: you can submit only after changing something. It understands free-form refactoring in context and points out regressions and trade-offs, but the same submission can vary by a few points, and each grading takes 20–60 seconds.
- **Rule-based check**: built-in problems only. Grades instantly with regex rules. Fast and deterministic, but it only looks at fixed points, so a different way of writing the same idea can be missed.
- **Model solution**: opens only after a successful grading, so you try first. Built-in problems already have answers, so the AI only grades and explains them.

</details>

<details>
<summary><b>Settings</b></summary>

- **Language**: English (default), 한국어, 简体中文, 日本語. Applies to the screens, the built-in problems and the AI's answers; the app restarts to switch.
- **AI**: Claude Code / Codex, sign-in status, [Open sign-in window]
- **Model and effort**: reads the model list and each model's effort levels (low to max) from the signed-in CLI. Leave empty for the CLI default. Higher effort is more thorough but slower.
- **Theme**: follow Windows / light / dark
- **Problem folder**, **Problem pack folder**: open the folder

</details>

<details>
<summary><b>Where things are saved · deleting problems · restoring model solutions</b></summary>

| What | Where |
|---|---|
| Settings | `%APPDATA%\RefactorTrainer\settings.json` |
| AI-generated problems | `%APPDATA%\RefactorTrainer\challenges\<pack id>-<date>.json` (`r2-<date>.json` for *Refactoring, 2nd Edition*) |
| Fixed model solutions of built-in problems | A JSON with the same id in the same folder, used from the next start |
| Training packs | `%APPDATA%\RefactorTrainer\packs\<folder>\PACK.md` |

- Any `*.json` you put in the problem folder is loaded too. Schema: [`docs/sample-challenge.json`](docs/sample-challenge.json) (`rules[].kind` = `addGoodPattern` · `removeAntiPattern` · `replace`)
- Problems with a saved file show a 🗑 button next to the title: **Delete this problem** for AI-generated problems, **Restore the original model solution** for built-in ones (with a confirmation dialog).

</details>

<details>
<summary><b>22 built-in problems</b> (5 modes)</summary>

| Mode | Problem | Difficulty |
|---|---|---|
| Optimization | GetComponent called every frame in Update | Easy |
| Optimization | Tag comparison with .tag == string → CompareTag | Easy |
| Optimization | Allocations every frame in Update (new/LINQ/Distance) | Medium |
| Optimization | String += in a loop → StringBuilder | Medium |
| Optimization | Instantiate/Destroy for every bullet → object pooling | Hard |
| Readability | Deeply nested ifs → guard clauses | Easy |
| Readability | Meaningless names + magic numbers | Easy |
| Readability | if returning true/false → return the expression | Easy |
| Readability | One method doing too much → decompose | Medium |
| Readability | Vague names + explanatory comments → names that explain | Medium |
| Architecture | One class handles state, saving and UI (SRP) | Medium |
| Architecture | enum switch branches → polymorphism | Medium |
| Architecture | FindObjectOfType → [SerializeField] injection | Medium |
| Architecture | Direct system calls (tight coupling) → C# events | Hard |
| Architecture | new on concrete classes → depend on interfaces (DI) | Hard |
| Safety | Using a possibly null argument → null guard | Easy |
| Safety | Division without a zero check + integer division | Easy |
| Safety | Exact float == comparison → approximate comparison | Easy |
| Safety | Removing from a collection inside foreach → safe removal | Medium |
| Data structures | List.Contains in a loop → HashSet | Medium |
| Data structures | Linear search in a list → Dictionary lookup | Medium |
| Data structures | Non-generic ArrayList (boxing) → generic collections | Medium |

</details>

<details>
<summary><b>For developers</b>: project layout · self-checks</summary>

| Project | Role |
|---|---|
| `RefactorTrainer.Core` | Problem data and storage, rule-based evaluator, AI generation, grading and model-solution discussion (`AiTrainer`), the *Refactoring, 2nd Edition* catalog, training packs (`TrainingPacks`), settings. No WPF dependency. |
| `RefactorTrainer.App` | WPF desktop UI (MVVM, [WPF-UI](https://github.com/lepoco/wpfui) Fluent theme, [MdXaml](https://github.com/whistyun/MdXaml) markdown, [AvalonEdit](https://github.com/icsharpcode/AvalonEdit) editor). |
| `RefactorTrainer.SelfTest` | Checks the built-in problem rules, and uses fake AI answers to check generation, grading, model-solution fixes, saving, and training-pack loading and prompts. |
| `external/AgentCli.Extensions.AI` | Library that uses the signed-in Claude Code and Codex CLIs as an `IChatClient` (source included, MIT). |

```powershell
# Rule integrity + AI generation, grading and saving checks (no AI calls)
dotnet run --project src/RefactorTrainer.SelfTest

# App startup check (builds and renders the window, then exits; exit code 0 means OK)
dotnet run --project src/RefactorTrainer.App -- --smoke
```

</details>

## License

[MIT](LICENSE) © 2026 dlstjd0237. The bundled `external/AgentCli.Extensions.AI` is also MIT.
