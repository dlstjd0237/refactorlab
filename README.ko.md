# RefactorTrainer

[English](README.md) | **한국어** | [简体中文](README.zh-CN.md) | [日本語](README.ja.md)

**게임 클라이언트 코드를 직접 리팩터링하고, AI 에게 채점·해설·모범답안을 받는 Windows 연습 앱입니다.**
기본은 Unity C# 이고, 출제 팩으로 axmol C++·Python 등 다른 언어 문제도 낼 수 있습니다.

![문제를 풀고 AI 채점을 받은 화면](docs/images/main-ko.png)

## 특징

- **AI 가 문제를 만듭니다** — 「리팩터링 2판」 기법 66개나 직접 추가한 출제 팩을 기준으로 원본 코드, 설명, 채점 기준, 정답까지 만듭니다.
- **AI 가 채점하고 해설합니다** — 점수(0~100), 잘한 점, 아쉬운 점, 기법의 동기와 절차를 알려 줍니다. 동작이 바뀐 제출은 40점을 넘지 않습니다.
- **모범답안을 AI 와 이야기해 고칩니다** — 지적이 맞으면 고친 답을 바로 저장합니다.
- **API 키가 필요 없습니다** — PC 에 로그인된 Claude Code(Claude 구독)나 Codex(ChatGPT 구독) CLI 를 그대로 씁니다.
- **내장 문제 22개** — 최적화, 가독성, 구조, 안전성, 자료구조. AI 없이 룰 기반으로 바로 채점할 수도 있습니다.
- **4개 언어** — English(기본), 한국어, 简体中文, 日本語. AI 도 고른 언어로 답합니다.

## 빠른 시작

준비물
- Windows, [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0)
- AI 기능을 쓰려면 [Claude Code](https://docs.claude.com/en/docs/claude-code) 또는 [Codex CLI](https://github.com/openai/codex) 를 설치하고 로그인

```powershell
git clone https://github.com/dlstjd0237/refactorlab.git
cd refactorlab
dotnet run --project src/RefactorTrainer.App -c Release
```

> 처음에는 영어로 켜집니다. 오른쪽 위 ⚙ → **Language** 에서 한국어로 바꾸세요.

<details>
<summary>.NET 설치 없이 실행되는 exe 하나로 만들기</summary>

```powershell
dotnet publish src/RefactorTrainer.App -c Release -r win-x64 --self-contained true `
  -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -p:EnableCompressionInSingleFile=true `
  -o publish/standalone
```

</details>

## 쓰는 법

1. **문제 고르기** — 왼쪽 목록에서 내장 문제를 고르거나, 왼쪽 아래 **AI 출제**에서 팩·기법·난이도를 고르고 **문제 만들기**를 누릅니다(1~3분).
2. **리팩터링** — 가운데 오른쪽 편집기에서 원본 코드를 고칩니다. **Ctrl+Space** 로 자동완성.
3. **AI 채점 · 해설** — 오른쪽에 점수 → 해설 → 채점 기준 → 모범답안이 차례로 나옵니다.
4. **모범답안 대화** — 모범답안이 이상하면 아래 입력칸에 적습니다. AI 가 맞다고 보면 고쳐서 저장하고, 아니면 이유를 설명합니다.

| 해설 · 모범답안 · 모범답안 대화 | 설정 ⚙ |
|---|---|
| ![해설과 모범답안](docs/images/solution-ko.png) | ![설정 창](docs/images/settings-ko.png) |

> 풀던 코드는 문제를 바꿔도 문제별로 남습니다(앱을 끄면 사라짐). 채점이나 대화 중에 문제를 바꾸면 그 요청은 멈춥니다.

## 출제 팩 추가하기

AI 출제 기준은 **출제 팩**으로 늘립니다. 폴더 하나에 `PACK.md` 하나를 넣으면 됩니다(Claude Code 스킬의 `SKILL.md` 와 같은 방식).

```
%APPDATA%\RefactorTrainer\packs\
  solid\PACK.md
  clean-code-cpp\PACK.md
```

```markdown
---
name: 클린 코드 C++
language: cpp
context: axmol 모바일 게임 클라이언트
---
첫 제목 전까지의 글은 AI 에게 주는 공통 지침입니다.
(어떤 코드를 내야 하는지, 무엇을 감점할지 등)

## 함수는 작게
이 항목으로 문제를 낼 때 AI 가 참고할 설명.

## 의도를 드러내는 이름
...
```

| 머리말 | 뜻 | 비우면 |
|---|---|---|
| `name` | 목록에 보일 이름 | 폴더 이름 |
| `description` | 모드 설명 | 없음 |
| `id` | 문제 Id·파일 이름에 쓰는 영문 id | 폴더 이름 |
| `language` | 문제 코드 언어 — `csharp`, `cpp`, `python`, `java`, `javascript`, `lua` 등 | C# |
| `context` | 코드가 나올 분야 — 예: `axmol 모바일 게임 클라이언트` | C# 은 Unity 게임 클라이언트, 그 밖은 게임 클라이언트 |

- **본문**: `##` 제목 하나가 문제를 낼 항목 하나입니다. 항목을 묶으려면 `##` 를 묶음 이름으로, `###` 를 항목으로 씁니다. 지침과 항목 설명은 출제·채점·모범답안 대화에 모두 들어갑니다.
- **시작하기**: ⚙ → 출제 팩 폴더 → **예시 팩 만들기**를 누르면 [예시 팩](docs/sample-pack/solid/PACK.md)이 고른 언어로 생깁니다.
- **고친 뒤**: AI 출제 칸의 ↻ 로 다시 읽습니다. 읽지 못한 팩은 아래 상태 줄에 이유가 나옵니다.
- **다른 언어**: 출제·채점·모범답안 대화가 그 언어로 진행됩니다. 편집기 색은 C#, C++, Java, JavaScript/TypeScript, Python 만 구분하고, C# 키워드·Unity API 자동완성은 C# 문제에서만 나옵니다.
- 팩을 지워도 이미 만든 문제는 남고, 만들 때의 언어 그대로입니다.

## 더 알아보기

<details>
<summary><b>채점 방식</b> — AI 채점과 룰 기반 평가</summary>

- **AI 채점 · 해설**: 원본에서 바뀐 게 있어야 제출됩니다. 자유로운 리팩터링도 맥락으로 이해하고 회귀·트레이드오프까지 짚지만, 같은 제출도 몇 점씩 달라질 수 있고 한 번에 20~60초 걸립니다.
- **룰 기반 평가**: 내장 문제만. 정규식 규칙으로 즉시 채점합니다. 빠르고 결정적이지만 정해진 포인트만 보므로, 의도는 같아도 표현이 다르면 놓칠 수 있습니다.
- **모범답안**: 채점에 성공한 뒤에만 열립니다(먼저 풀어 보도록). 내장 문제는 이미 정답이 있어서 AI 는 채점·해설만 합니다.

</details>

<details>
<summary><b>설정 항목</b></summary>

- **언어**: English(기본), 한국어, 简体中文, 日本語. 화면, 내장 문제, AI 답변에 모두 적용되고, 바꾸면 앱을 다시 시작합니다.
- **AI**: Claude Code / Codex, 로그인 상태 확인, [로그인 창 열기]
- **모델 · Effort(생각 강도)**: 로그인된 CLI 에서 모델 목록과 모델별 effort 단계(low ~ max)를 가져옵니다. 비우면 CLI 기본값. 높을수록 꼼꼼하지만 느립니다.
- **테마**: Windows 설정 따라가기 / 라이트 / 다크
- **문제 저장 폴더**, **출제 팩 폴더**: 폴더 열기

</details>

<details>
<summary><b>저장 위치 · 문제 삭제 · 모범답안 되돌리기</b></summary>

| 무엇 | 어디 |
|---|---|
| 설정 | `%APPDATA%\RefactorTrainer\settings.json` |
| AI 가 만든 문제 | `%APPDATA%\RefactorTrainer\challenges\<팩 id>-<날짜>.json` (리팩터링 2판은 `r2-<날짜>.json`) |
| 고친 내장 문제 모범답안 | 같은 폴더에 같은 Id 의 JSON. 다음 실행부터 그 답을 씁니다 |
| 출제 팩 | `%APPDATA%\RefactorTrainer\packs\<폴더>\PACK.md` |

- 문제 저장 폴더에 직접 만든 `*.json` 을 넣어도 함께 읽습니다. 스키마: [`docs/sample-challenge.json`](docs/sample-challenge.json) (`rules[].kind` = `addGoodPattern` · `removeAntiPattern` · `replace`)
- 저장 파일이 있는 문제는 제목 옆에 🗑 버튼이 보입니다. AI 가 만든 문제면 **이 문제 삭제**, 내장 문제면 **원래 모범답안으로 되돌리기**입니다(확인 창을 거침).

</details>

<details>
<summary><b>내장 문제 22개</b> (5개 모드)</summary>

| 모드 | 문제 | 난이도 |
|---|---|---|
| 최적화 | Update에서 매 프레임 GetComponent 호출 | Easy |
| 최적화 | 태그 비교에 .tag == 문자열 → CompareTag | Easy |
| 최적화 | Update에서 매 프레임 메모리 할당 (new/LINQ/Distance) | Medium |
| 최적화 | 루프에서 문자열 += → StringBuilder | Medium |
| 최적화 | 총알을 매번 Instantiate/Destroy → 오브젝트 풀링 | Hard |
| 가독성 | 깊게 중첩된 if → 가드 클로즈 | Easy |
| 가독성 | 의미 없는 이름 + 매직 넘버 | Easy |
| 가독성 | if로 true/false 반환 → 식 직접 반환 | Easy |
| 가독성 | 한 메서드가 너무 많은 일 → 메서드 분해 | Medium |
| 가독성 | 모호한 이름 + 설명 주석 → 이름으로 설명 | Medium |
| 구조 | 상태·저장·UI를 한 클래스가 다 함 (SRP) | Medium |
| 구조 | enum switch 분기 → 다형성 | Medium |
| 구조 | FindObjectOfType → [SerializeField] 주입 | Medium |
| 구조 | 시스템 직접 호출(강결합) → C# 이벤트 | Hard |
| 구조 | 구체 클래스 직접 new → 인터페이스 의존(DI) | Hard |
| 안전성 | null일 수 있는 인자 바로 사용 → null 가드 | Easy |
| 안전성 | 0 검사 없는 나눗셈 + 정수 나눗셈 | Easy |
| 안전성 | float == 정확 비교 → 근사 비교 | Easy |
| 안전성 | foreach 중 컬렉션 Remove → 안전 제거 | Medium |
| 자료구조 | 루프 안 List.Contains → HashSet | Medium |
| 자료구조 | 리스트 선형 탐색 → Dictionary 조회 | Medium |
| 자료구조 | 비제네릭 ArrayList(박싱) → 제네릭 컬렉션 | Medium |

</details>

<details>
<summary><b>개발자용</b> — 프로젝트 구성 · 자체 점검</summary>

| 프로젝트 | 역할 |
|---|---|
| `RefactorTrainer.Core` | 문제 데이터·저장, 룰 기반 평가기, AI 출제·채점·모범답안 대화(`AiTrainer`), 리팩터링 2판 카탈로그, 출제 팩(`TrainingPacks`), 설정. WPF 비의존. |
| `RefactorTrainer.App` | WPF 데스크톱 UI (MVVM, [WPF-UI](https://github.com/lepoco/wpfui) Fluent 테마, [MdXaml](https://github.com/whistyun/MdXaml) 마크다운, [AvalonEdit](https://github.com/icsharpcode/AvalonEdit) 편집기). |
| `RefactorTrainer.SelfTest` | 내장 문제 룰 검증 + 가짜 AI 답으로 출제·채점·모범답안 수정·저장, 출제 팩 읽기·프롬프트 검증. |
| `external/AgentCli.Extensions.AI` | 로그인된 Claude Code·Codex CLI 를 `IChatClient` 로 쓰는 라이브러리(소스 포함, MIT). |

```powershell
# 룰 무결성 + AI 출제·채점·저장 검증 (AI 호출 없음)
dotnet run --project src/RefactorTrainer.SelfTest

# 앱 시작 점검 (창 구성·렌더 후 바로 종료, exit 0 이면 정상)
dotnet run --project src/RefactorTrainer.App -- --smoke
```

</details>

## 라이선스

[MIT](LICENSE) © 2026 dlstjd0237. 포함된 `external/AgentCli.Extensions.AI` 도 MIT 입니다.
