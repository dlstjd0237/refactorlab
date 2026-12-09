# RefactorTrainer — a refactoring trainer for Unity/axmol developers

**English** | [한국어](README.ko.md) | [简体中文](README.zh-CN.md) | [日本語](README.ja.md)

A desktop practice app that helps game client developers (Unity C# / axmol C++) build skill in **optimization** and **code readability and structure**.

> The app is available in **English, 한국어, 简体中文 and 日本語** (Settings ⚙ → Language, English by default). The AI writes problems, grading and feedback in the language you choose.

How it works:

1. Pick a problem: a built-in one (optimization / readability / architecture / safety / data structures), or **a new one the AI writes from *Refactoring, 2nd Edition* or from a training pack you add**
2. Read the original code and **refactor it yourself** in the editor on the right
3. Get **AI grading and feedback**: score, then explanation, then the model answer
4. If the model answer looks wrong, **talk it through with the AI** and fix it (the fixed answer is saved right away)

The AI runs through the **Claude Code** (Claude subscription) or **Codex** (ChatGPT subscription) CLI you are already signed in to on your PC. No API key is needed.

---

## Quick start

Requirements: Windows, .NET 8 SDK. For the AI features, install and sign in to [Claude Code](https://docs.claude.com/en/docs/claude-code) or the [Codex CLI](https://github.com/openai/codex).

```powershell
git clone https://github.com/dlstjd0237/refactorlab.git
cd refactorlab
dotnet run --project src/RefactorTrainer.App -c Release
```

Build a single self-contained exe (runs without .NET installed):

```powershell
dotnet publish src/RefactorTrainer.App -c Release -r win-x64 --self-contained true `
  -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -p:EnableCompressionInSingleFile=true `
  -o publish/standalone
```

---

## Usage

### Layout

| Area | Contents |
|---|---|
| Left | Mode, difficulty filter, problem list; **AI problem generator** at the bottom |
| Center | Problem description, original code (read-only) and your refactoring (editable), action buttons |
| Right | Results: AI score → rule score → explanation and rubric → model answer → model-answer chat |
| Bottom | Progress, and the AI, model and sign-in status in use |

Your work in progress is kept per problem when you switch problems (it is lost when the app closes). Switching problems during grading or a chat cancels that request.

### AI-generated problems

At the bottom left, pick a training pack (default: *Refactoring, 2nd Edition*), a technique (for the built-in pack, the 66 techniques of the catalog in chapters 6–12, or random) and a difficulty, then press **Generate** (1–3 minutes).
The AI writes the original Unity C# code, the problem description, the rubric and **its own model answer**, and saves them to
`%APPDATA%\RefactorTrainer\challenges\<pack id>-<date>.json` (`r2-<date>.json` for the built-in pack). They appear under the mode "<pack name> (AI)".

### Adding training packs (like skills)

You can add your own criteria for AI-generated problems as **training packs**. *Refactoring, 2nd Edition* is built in; each additional pack is one folder with one `PACK.md`, the same idea as a Claude Code skill's `SKILL.md`.

```
%APPDATA%\RefactorTrainer\packs\
  solid\PACK.md
  clean-code\PACK.md
```

```markdown
---
name: SOLID principles
description: Problems on the five SOLID object-oriented design principles.
id: solid
---
Everything before the first heading is shared guidance for the AI
(what kind of code to write, what to take points off for, and so on).

## Single Responsibility Principle (SRP)
Notes the AI uses when writing a problem for this item.

## Open/Closed Principle (OCP)
...
```

- Front matter: `name` is shown in the list, `description` is the mode description (optional), `id` is used in problem ids and file names (optional; defaults to the folder name).
- `language` is the language of the problem code (`csharp`, `cpp`, `python`, `java`, `javascript`, `lua`, … ; optional, defaults to C#), and `context` is where that code comes from, for example `axmol mobile game client` (optional; defaults to a Unity game client for C#). The AI writes, grades and revises in that language, and the editor highlights C#, C++, Java, JavaScript/TypeScript and Python; other languages are shown without colors.
- Each `##` heading is one item to write problems for. To group items, use `##` for group names and `###` for items.
- The guidance and item notes are sent to the AI when it writes problems, grades them and discusses the model answer.
- In Settings (⚙) → **Training pack folder**, open the folder, or press **Create sample pack** to create an example like [`docs/sample-pack/solid/PACK.md`](docs/sample-pack/solid/PACK.md), written in the language you have selected.
- After editing a pack, press ↻ in the generator panel to reload. Packs that fail to load are reported, with the reason, in the status bar.
- Problems you generate stay under the mode "<pack name> (AI)", even if you delete the pack later. Each problem stays in the language it was generated in.
- Code is Unity C# (the editor and grading prompts assume C#).

### Grading, explanations and model answers

- **AI grading and explanation**: you can submit only after changing something. You get a score (0–100), what you did well, what is missing, an explanation (the motivation and steps of the technique) and the rubric, and then the model answer opens. A submission that changes behavior scores no more than 40.
- **Rule-based check**: built-in problems only. Grades instantly with regex rules, no AI needed (this also requires a change from the original).
- **Model answer**: opens only after a successful grading, so you try first.
- Built-in problems already have answers, so the AI only grades and explains them.

### Model-answer chat

Type what looks wrong in the box under the model answer and the AI reviews it. If you are right, it applies the fixed code to the model answer and saves it; if not, it explains why and leaves the answer as is.
Example code the AI shows stays in the chat; only a full solution it marks separately replaces the model answer.
If you fix a built-in problem's model answer, a JSON file with the same id is created in the save folder and used from then on.

### Deleting problems and restoring model answers

Problems with a saved file show a 🗑 button next to the title: **Delete problem** for AI-generated problems, **Restore original model answer** for built-in ones (with a confirmation dialog).

### Settings (⚙)

- **Language**: English (default), 한국어, 简体中文, 日本語. Applies to the screens, the built-in problems and the AI's answers; the app restarts to switch.
- **AI**: Claude Code / Codex, sign-in status, [open sign-in window]
- **Model and effort**: reads the model list and each model's effort levels (low to max) from the signed-in CLI. Leave empty for the CLI default. Higher effort is more thorough but slower.
- **Theme**: follow Windows / light / dark
- **Problem folder**: AI-generated problems and fixed model answers. Any `*.json` you put there is loaded too (schema: [`docs/sample-challenge.json`](docs/sample-challenge.json), `rules[].kind` = `addGoodPattern` · `removeAntiPattern` · `replace`).
- **Training pack folder**: see above.

Settings are saved to `%APPDATA%\RefactorTrainer\settings.json`.

### Code editor

Based on [AvalonEdit](https://github.com/icsharpcode/AvalonEdit): C# syntax highlighting (VS Code Dark+/Light+ colors), line numbers, completion (as you type or with **Ctrl+Space**: C# keywords, Unity APIs and identifiers in the current code).

---

## Built-in challenges (5 modes, 22 problems)

| Mode | Challenge | Difficulty |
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

---

## Project layout

| Project | Role |
|---|---|
| `RefactorTrainer.Core` | Challenge data and storage, rule-based evaluator, AI generation, grading and model-answer chat (`AiTrainer`), the *Refactoring, 2nd Edition* catalog, training packs (`TrainingPacks`), settings. No WPF dependency. |
| `RefactorTrainer.App` | WPF desktop UI (MVVM, [WPF-UI](https://github.com/lepoco/wpfui) Fluent theme, [MdXaml](https://github.com/whistyun/MdXaml) markdown). |
| `RefactorTrainer.SelfTest` | Checks the built-in challenge rules, and uses fake AI answers to check generation, grading, model-answer fixes, saving, and training-pack loading and prompts. |
| `external/AgentCli.Extensions.AI` | Library that uses the signed-in Claude Code and Codex CLIs as an `IChatClient` (source included, MIT). |

### Self-checks

```powershell
# Rule integrity + AI generation, grading and saving checks (no AI calls)
dotnet run --project src/RefactorTrainer.SelfTest

# App startup check (builds and renders the window, then exits; exit code 0 means OK)
dotnet run --project src/RefactorTrainer.App -- --smoke
```

---

## Notes on grading

- **Rule-based** checks are fast and deterministic but only look at fixed points. They are regex heuristics, so a different way of writing the same idea can be missed.
- **AI grading** understands free-form refactoring in context and points out regressions and trade-offs, but the same submission can vary by a few points, and each grading takes 20–60 seconds.
- Together they give you an objective checklist and an expert review at once.

---

## License

[MIT](LICENSE) © 2026 dlstjd0237. The bundled `external/AgentCli.Extensions.AI` is also MIT.
