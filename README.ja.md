# RefactorTrainer — Unity/axmol 開発者のためのリファクタリングトレーナー

[English](README.md) | [한국어](README.ko.md) | [简体中文](README.zh-CN.md) | **日本語**

ゲームクライアント開発者（Unity C# / axmol C++）が**最適化**と**コードの読みやすさ・構造**のスキルを磨くための、デスクトップ練習アプリです。

> アプリは **English、한국어、简体中文、日本語** に対応しています（設定 ⚙ → 言語、既定は英語）。AI は選んだ言語で問題・採点・フィードバックを書きます。

使い方の流れ：

1. 問題を選ぶ：組み込み問題（最適化 / 可読性 / 設計 / 安全性 / データ構造）、または **AI が『リファクタリング 第2版』や追加したトレーニングパックをもとに新しく作る問題**
2. 元のコードを読み、右側のエディターで**自分でリファクタリング**する
3. **AI の採点とフィードバック**を受け取る：スコア、解説、模範解答の順
4. 模範解答がおかしいと思ったら、**AI と話し合って**修正する（修正した解答はすぐに保存されます）

AI は PC ですでにサインインしている **Claude Code**（Claude サブスクリプション）または **Codex**（ChatGPT サブスクリプション）の CLI をそのまま使います。API キーは不要です。

---

## クイックスタート

必要環境：Windows、.NET 8 SDK。AI 機能を使うには [Claude Code](https://docs.claude.com/en/docs/claude-code) または [Codex CLI](https://github.com/openai/codex) をインストールしてサインインしてください。

```powershell
git clone https://github.com/dlstjd0237/refactorlab.git
cd refactorlab
dotnet run --project src/RefactorTrainer.App -c Release
```

自己完結型の単一 exe をビルドする（.NET をインストールしなくても動きます）：

```powershell
dotnet publish src/RefactorTrainer.App -c Release -r win-x64 --self-contained true `
  -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -p:EnableCompressionInSingleFile=true `
  -o publish/standalone
```

---

## 使い方

### 画面構成

| 領域 | 内容 |
|---|---|
| 左 | モード、難易度フィルター、問題一覧。下部に **AI 問題ジェネレーター** |
| 中央 | 問題の説明、元のコード（読み取り専用）と自分のリファクタリング（編集可）、操作ボタン |
| 右 | 結果：AI スコア → ルールスコア → 解説と採点基準 → 模範解答 → 模範解答チャット |
| 下 | 進行状況と、使用中の AI・モデル・サインイン状態 |

問題を切り替えても、作業中のコードは問題ごとに保持されます（アプリを閉じると消えます）。採点中やチャット中に問題を切り替えると、そのリクエストはキャンセルされます。

### AI が作る問題

左下でトレーニングパック（既定：『リファクタリング 第2版』）、テクニック（組み込みパックでは第 6–12 章のカタログにある 66 個、またはランダム）、難易度を選び、**生成**を押します（1–3 分）。
AI が元の Unity C# コード、問題の説明、採点基準、そして**AI 自身の模範解答**を作成し、
`%APPDATA%\RefactorTrainer\challenges\<pack id>-<date>.json` に保存します（組み込みパックは `r2-<date>.json`）。問題はモード「<パック名> (AI)」に表示されます。

### トレーニングパックの追加（スキルのように）

AI が問題を作るときの基準を、**トレーニングパック**として独自に追加できます。『リファクタリング 第2版』は組み込みで、追加のパックはそれぞれフォルダー 1 つと `PACK.md` 1 つです。Claude Code スキルの `SKILL.md` と同じ考え方です。

```
%APPDATA%\RefactorTrainer\packs\
  solid\PACK.md
  clean-code\PACK.md
```

```markdown
---
name: SOLID 原則
description: オブジェクト指向設計の SOLID 5 原則に関する問題を出します。
id: solid
---
最初の見出しより前の文章は、AI への共通の指示です
（どんなコードを書くか、何を減点するか など）。

## 単一責任の原則 (SRP)
この項目で問題を作るときに AI が参照するメモ。

## オープン・クローズドの原則 (OCP)
...
```

- フロントマター：`name` は一覧に表示される名前、`description` はモードの説明（省略可）、`id` は問題 id とファイル名に使われます（省略可。既定はフォルダー名）。
- `language` は問題コードの言語（`csharp`、`cpp`、`python`、`java`、`javascript`、`lua` など。省略可、既定は C#）、`context` はコードが登場する分野（例：`axmol のモバイルゲームクライアント`。省略可、C# の既定は Unity のゲームクライアント）です。出題・採点・模範解答のチャットはその言語で行われ、エディターは C#・C++・Java・JavaScript/TypeScript・Python を色分けします（それ以外の言語は色なし）。
- `##` 見出し 1 つが、問題を作る項目 1 つです。項目をグループにまとめるには、`##` をグループ名、`###` を項目にします。
- 指示と項目のメモは、AI が問題を作るとき、採点するとき、模範解答について話し合うときに送られます。
- 設定（⚙）→ **トレーニングパックのフォルダー**でフォルダーを開くか、**サンプルパックを作成**を押すと、[`docs/sample-pack/solid/PACK.md`](docs/sample-pack/solid/PACK.md) のような例が選択中の言語で作られます。
- パックを編集したら、ジェネレーターパネルの ↻ を押して再読み込みします。読み込めなかったパックは、理由とともにステータスバーに表示されます。
- 生成した問題は、あとでパックを削除してもモード「<パック名> (AI)」に残ります。各問題は生成したときの言語のままです。
- コードは Unity C# です（エディターと採点プロンプトは C# を前提としています）。

### 採点・解説・模範解答

- **AI 採点と解説**：何か変更しないと提出できません。スコア（0–100）、良かった点、足りない点、解説（そのテクニックの動機と手順）、採点基準が表示され、続いて模範解答が開きます。動作を変えてしまった提出は 40 点を超えません。
- **ルールベースのチェック**：組み込み問題のみ。正規表現ルールで即座に採点し、AI は不要です（こちらも元のコードからの変更が必要です）。
- **模範解答**：先に自分で挑戦できるよう、採点が成功したあとにだけ開きます。
- 組み込み問題にはすでに解答があるため、AI は採点と解説だけを行います。

### 模範解答チャット

模範解答の下の入力欄におかしいと思う点を書くと、AI がレビューします。指摘が正しければ修正したコードを模範解答に反映して保存し、正しくなければ理由を説明して解答はそのままにします。
AI が示すサンプルコードはチャット内にだけ残り、AI が別途マークした完全な解答だけが模範解答を置き換えます。
組み込み問題の模範解答を修正すると、同じ id の JSON ファイルが保存フォルダーに作られ、以降はそれが使われます。

### 問題の削除と模範解答の復元

保存ファイルがある問題には、タイトルの横に 🗑 ボタンが表示されます。AI が作った問題では**問題を削除**、組み込み問題では**元の模範解答に戻す**です（確認ダイアログが出ます）。

### 設定（⚙）

- **言語**：English（既定）、한국어、简体中文、日本語。画面、組み込み問題、AI の回答に適用され、切り替えるとアプリが再起動します。
- **AI**：Claude Code / Codex、サインイン状態、[サインインウィンドウを開く]
- **モデルと effort**：サインイン済みの CLI からモデル一覧と各モデルの effort レベル（low から max）を読み込みます。空欄なら CLI の既定値です。effort が高いほど丁寧ですが遅くなります。
- **テーマ**：Windows に合わせる / ライト / ダーク
- **問題フォルダー**：AI が作った問題と修正した模範解答。ここに置いた `*.json` も読み込まれます（スキーマ：[`docs/sample-challenge.json`](docs/sample-challenge.json)、`rules[].kind` = `addGoodPattern` · `removeAntiPattern` · `replace`）。
- **トレーニングパックのフォルダー**：上記を参照。

設定は `%APPDATA%\RefactorTrainer\settings.json` に保存されます。

### コードエディター

[AvalonEdit](https://github.com/icsharpcode/AvalonEdit) ベース：C# のシンタックスハイライト（VS Code Dark+/Light+ の配色）、行番号、補完（入力中に自動、または **Ctrl+Space**：C# キーワード、Unity API、現在のコード内の識別子）。

---

## 組み込みチャレンジ（5 モード、22 問）

| モード | チャレンジ | 難易度 |
|---|---|---|
| 最適化 | Update で毎フレーム GetComponent を呼ぶ | Easy |
| 最適化 | .tag == 文字列でのタグ比較 → CompareTag | Easy |
| 最適化 | Update で毎フレームのメモリ確保（new/LINQ/Distance） | Medium |
| 最適化 | ループ内での文字列 += → StringBuilder | Medium |
| 最適化 | 弾ごとに Instantiate/Destroy → オブジェクトプール | Hard |
| 可読性 | 深くネストした if → ガード節 | Easy |
| 可読性 | 意味のない名前 + マジックナンバー | Easy |
| 可読性 | if で true/false を返す → 式をそのまま返す | Easy |
| 可読性 | 1 つのメソッドが多くを抱えすぎ → 分割 | Medium |
| 可読性 | あいまいな名前 + 説明コメント → 意図が伝わる名前 | Medium |
| 設計 | 1 つのクラスが状態・セーブ・UI を担当（SRP） | Medium |
| 設計 | enum の switch 分岐 → ポリモーフィズム | Medium |
| 設計 | FindObjectOfType → [SerializeField] による注入 | Medium |
| 設計 | システムの直接呼び出し（密結合）→ C# イベント | Hard |
| 設計 | 具象クラスを直接 new → インターフェースに依存（DI） | Hard |
| 安全性 | null かもしれない引数をそのまま使う → null ガード | Easy |
| 安全性 | ゼロチェックのない除算 + 整数除算 | Easy |
| 安全性 | float の == による厳密比較 → 近似比較 | Easy |
| 安全性 | foreach 中にコレクションから削除 → 安全な削除 | Medium |
| データ構造 | ループ内の List.Contains → HashSet | Medium |
| データ構造 | リストの線形探索 → Dictionary による検索 | Medium |
| データ構造 | 非ジェネリックの ArrayList（ボックス化）→ ジェネリックコレクション | Medium |

---

## プロジェクト構成

| プロジェクト | 役割 |
|---|---|
| `RefactorTrainer.Core` | チャレンジデータと保存、ルールベースの評価器、AI による問題生成・採点・模範解答チャット（`AiTrainer`）、『リファクタリング 第2版』のカタログ、トレーニングパック（`TrainingPacks`）、設定。WPF には依存しません。 |
| `RefactorTrainer.App` | WPF デスクトップ UI（MVVM、[WPF-UI](https://github.com/lepoco/wpfui) Fluent テーマ、[MdXaml](https://github.com/whistyun/MdXaml) Markdown）。 |
| `RefactorTrainer.SelfTest` | 組み込みチャレンジのルールを検証し、偽の AI 応答を使って問題生成、採点、模範解答の修正、保存、トレーニングパックの読み込みとプロンプトを検証します。 |
| `external/AgentCli.Extensions.AI` | サインイン済みの Claude Code と Codex の CLI を `IChatClient` として使うライブラリ（ソース同梱、MIT）。 |

### セルフチェック

```powershell
# Rule integrity + AI generation, grading and saving checks (no AI calls)
dotnet run --project src/RefactorTrainer.SelfTest

# App startup check (builds and renders the window, then exits; exit code 0 means OK)
dotnet run --project src/RefactorTrainer.App -- --smoke
```

---

## 採点についてのメモ

- **ルールベース**のチェックは高速で結果が一定ですが、決まったポイントしか見ません。正規表現によるヒューリスティックなので、同じ意図でも書き方が違うと見逃すことがあります。
- **AI 採点**は自由な形のリファクタリングも文脈から理解し、デグレやトレードオフも指摘しますが、同じ提出でも数点ぶれることがあり、1 回の採点に 20–60 秒かかります。
- 両方を組み合わせれば、客観的なチェックリストと専門家のレビューを同時に得られます。

---

## ライセンス

[MIT](LICENSE) © 2026 dlstjd0237。同梱の `external/AgentCli.Extensions.AI` も MIT です。
