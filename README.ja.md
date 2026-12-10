# RefactorTrainer

[English](README.md) | [한국어](README.ko.md) | [简体中文](README.zh-CN.md) | **日本語**

**ゲームクライアントのコードを自分でリファクタリングし、AI から採点・解説・模範解答を受け取る Windows 用の練習アプリです。**
既定は Unity C# ですが、出題パックを使えば axmol C++ や Python など他の言語の問題も出せます。

![問題を解いて AI 採点を受けた画面](docs/images/main-en.png)

## 特長

- **AI が問題を作る** — 『リファクタリング 第2版』の 66 の手法、または自分で追加した出題パックをもとに、元のコード・説明・採点基準・正解まで作ります。
- **AI が採点・解説する** — 点数（0〜100）、良かった点、足りなかった点、手法の動機と手順を伝えます。動作が変わった提出は 40 点を超えません。
- **模範解答を AI と話して直せる** — 指摘が正しければ、直した解答をすぐ保存します。
- **API キー不要** — PC でログイン済みの Claude Code（Claude サブスクリプション）または Codex（ChatGPT サブスクリプション）の CLI をそのまま使います。
- **組み込み問題 22 問** — 最適化、可読性、設計、安全性、データ構造。AI なしのルールベース評価で即時採点もできます。
- **4 言語対応** — English（既定）、한국어、简体中文、日本語。AI も選んだ言語で答えます。

## クイックスタート

必要なもの
- Windows、[.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0)
- AI 機能を使うには [Claude Code](https://docs.claude.com/en/docs/claude-code) または [Codex CLI](https://github.com/openai/codex) をインストールしてログイン

```powershell
git clone https://github.com/dlstjd0237/refactorlab.git
cd refactorlab
dotnet run --project src/RefactorTrainer.App -c Release
```

> 最初は英語で起動します。右上の ⚙ → **Language** で日本語に切り替えてください。

<details>
<summary>.NET なしで動く exe 1 つにまとめる</summary>

```powershell
dotnet publish src/RefactorTrainer.App -c Release -r win-x64 --self-contained true `
  -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -p:EnableCompressionInSingleFile=true `
  -o publish/standalone
```

</details>

## 使い方

1. **問題を選ぶ** — 左の一覧から組み込み問題を選ぶか、左下の **AI 出題** でパック・手法・難易度を選んで **問題を作成** を押します（1〜3 分）。
2. **リファクタリング** — 中央右のエディターで元のコードを直します。**Ctrl+Space** で補完。
3. **AI 採点 · 解説** — 右側に点数 → 解説 → 採点基準 → 模範解答の順で表示されます。
4. **模範解答について AI と話す** — 模範解答がおかしければ下の入力欄に書きます。AI が正しいと判断すれば直して保存し、そうでなければ理由を説明します。

| 解説 · 模範解答 · 会話 | 設定 ⚙ |
|---|---|
| ![解説と模範解答](docs/images/solution-en.png) | ![設定画面](docs/images/settings-en.png) |

> 解いている途中のコードは、問題を切り替えても問題ごとに残ります（アプリを閉じると消えます）。採点や会話の途中で問題を切り替えると、その要求は止まります。

## 出題パックを追加する

AI 出題の基準は **出題パック** で増やせます。フォルダー 1 つに `PACK.md` を 1 つ置くだけです（Claude Code のスキルの `SKILL.md` と同じ考え方）。

```
%APPDATA%\RefactorTrainer\packs\
  solid\PACK.md
  clean-code-cpp\PACK.md
```

```markdown
---
name: クリーンコード C++
language: cpp
context: axmol モバイルゲームクライアント
---
最初の見出しまでの文章は、AI への共通の指示です。
（どんなコードを出すか、何を減点するか など）

## 関数は小さく
この項目で問題を作るときに AI が参考にする説明。

## 意図が伝わる名前
...
```

| ヘッダー | 意味 | 空のとき |
|---|---|---|
| `name` | 一覧に表示する名前 | フォルダー名 |
| `description` | モードの説明 | なし |
| `id` | 問題 Id・ファイル名に使う英字 id | フォルダー名 |
| `language` | 問題コードの言語 — `csharp`、`cpp`、`python`、`java`、`javascript`、`lua` など | C# |
| `context` | コードの分野 — 例: `axmol モバイルゲームクライアント` | C# は Unity ゲームクライアント、それ以外はゲームクライアント |

- **本文**: `##` の見出し 1 つが出題項目 1 つです。項目をまとめるときは `##` をグループ名、`###` を項目にします。指示と項目の説明は、出題・採点・模範解答の会話すべてに使われます。
- **はじめ方**: ⚙ → 出題パックフォルダー → **サンプルパックを作成** で、選んだ言語の[サンプルパック](docs/sample-pack/solid/PACK.md)ができます。
- **編集したら**: AI 出題欄の ↻ で読み直します。読み込めなかったパックは、下のステータスバーに理由が出ます。
- **他の言語**: 出題・採点・会話がその言語で進みます。エディターの色分けは C#、C++、Java、JavaScript/TypeScript、Python のみで、C# キーワード・Unity API の補完は C# の問題でだけ出ます。
- パックを消しても作った問題は残り、作ったときの言語のままです。

## 詳しく

<details>
<summary><b>採点のしくみ</b> — AI 採点とルールベース評価</summary>

- **AI 採点 · 解説**: 元のコードから何か変えないと提出できません。自由なリファクタリングも文脈で理解し、退行やトレードオフまで指摘しますが、同じ提出でも数点ぶれることがあり、1 回に 20〜60 秒かかります。
- **ルールベース評価**: 組み込み問題のみ。正規表現のルールで即時に採点します。速く結果が一定ですが、決まったポイントしか見ないため、意図が同じでも書き方が違うと見落とすことがあります。
- **模範解答**: 採点に成功した後にだけ開きます（まず自分で解くため）。組み込み問題はすでに正解があるので、AI は採点と解説だけを行います。

</details>

<details>
<summary><b>設定項目</b></summary>

- **言語**: English（既定）、한국어、简体中文、日本語。画面、組み込み問題、AI の回答すべてに適用され、変えるとアプリが再起動します。
- **AI**: Claude Code / Codex、ログイン状態の確認、[ログイン画面を開く]
- **モデル · Effort（思考の強さ）**: ログイン済みの CLI からモデル一覧とモデルごとの effort 段階（low〜max）を読み込みます。空なら CLI の既定値。高いほど丁寧ですが遅くなります。
- **テーマ**: Windows の設定に従う / ライト / ダーク
- **問題の保存フォルダー**、**出題パックフォルダー**: フォルダーを開く

</details>

<details>
<summary><b>保存場所 · 問題の削除 · 模範解答を戻す</b></summary>

| 何を | どこに |
|---|---|
| 設定 | `%APPDATA%\RefactorTrainer\settings.json` |
| AI が作った問題 | `%APPDATA%\RefactorTrainer\challenges\<パック id>-<日付>.json`（『リファクタリング 第2版』は `r2-<日付>.json`） |
| 直した組み込み問題の模範解答 | 同じフォルダーに同じ Id の JSON。次の起動からその解答を使います |
| 出題パック | `%APPDATA%\RefactorTrainer\packs\<フォルダー>\PACK.md` |

- 問題の保存フォルダーに自作の `*.json` を置いても一緒に読み込みます。スキーマ: [`docs/sample-challenge.json`](docs/sample-challenge.json)（`rules[].kind` = `addGoodPattern` · `removeAntiPattern` · `replace`）
- 保存ファイルがある問題はタイトルの横に 🗑 ボタンが出ます。AI が作った問題なら **この問題を削除**、組み込み問題なら **元の模範解答に戻す** です（確認画面あり）。

</details>

<details>
<summary><b>組み込み問題 22 問</b>（5 モード）</summary>

| モード | 問題 | 難易度 |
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

</details>

<details>
<summary><b>開発者向け</b> — プロジェクト構成 · セルフチェック</summary>

| プロジェクト | 役割 |
|---|---|
| `RefactorTrainer.Core` | 問題データと保存、ルールベースの評価器、AI による出題・採点・模範解答の会話（`AiTrainer`）、『リファクタリング 第2版』のカタログ、出題パック（`TrainingPacks`）、設定。WPF には依存しません。 |
| `RefactorTrainer.App` | WPF デスクトップ UI（MVVM、[WPF-UI](https://github.com/lepoco/wpfui) Fluent テーマ、[MdXaml](https://github.com/whistyun/MdXaml) Markdown、[AvalonEdit](https://github.com/icsharpcode/AvalonEdit) エディター）。 |
| `RefactorTrainer.SelfTest` | 組み込み問題のルールを検証し、偽の AI 応答で出題・採点・模範解答の修正・保存、出題パックの読み込みとプロンプトを検証します。 |
| `external/AgentCli.Extensions.AI` | ログイン済みの Claude Code と Codex の CLI を `IChatClient` として使うライブラリ（ソース同梱、MIT）。 |

```powershell
# ルールの整合性 + AI 出題・採点・保存の検証（AI 呼び出しなし）
dotnet run --project src/RefactorTrainer.SelfTest

# アプリ起動チェック（画面を組み立てて描画した後すぐ終了、exit 0 なら正常）
dotnet run --project src/RefactorTrainer.App -- --smoke
```

</details>

## ライセンス

[MIT](LICENSE) © 2026 dlstjd0237。同梱の `external/AgentCli.Extensions.AI` も MIT です。
