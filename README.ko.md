# RefactorTrainer — Unity/axmol 리팩토링 트레이너

[English](README.md) | **한국어** | [简体中文](README.zh-CN.md) | [日本語](README.ja.md)

게임 클라이언트 개발자(Unity C# / axmol C++)가 **최적화**와 **코드 가독성·구조** 실력을 기르도록 만든 데스크톱 훈련 프로그램입니다.

흐름:

1. 문제를 고릅니다 — 내장 문제(최적화 / 가독성 / 구조 / 안전성 / 자료구조) 또는 **AI 가 「리팩터링 2판」이나 직접 추가한 출제 팩 기준으로 새로 만든 문제**
2. 원본 코드를 보고 오른쪽 에디터에서 **직접 리팩토링**
3. **AI 채점·해설** → 성적 → 해설 → 모범답안 순서로 받습니다
4. 모범답안이 이상하면 **AI 와 이야기해 고칩니다**(고친 답은 바로 저장)

AI 는 이 PC 에 로그인된 **Claude Code**(Claude 구독) 또는 **Codex**(ChatGPT 구독) CLI 를 그대로 씁니다. API 키가 필요 없습니다.

> 화면은 **English, 한국어, 简体中文, 日本語**를 지원합니다(설정 ⚙ → 언어, 기본은 영어). AI 도 고른 언어로 문제·채점·해설을 씁니다.

---

## 빠른 시작

요구사항: Windows, .NET 8 SDK, AI 기능을 쓰려면 [Claude Code](https://docs.claude.com/en/docs/claude-code) 또는 [Codex CLI](https://github.com/openai/codex) 설치·로그인.

```powershell
git clone https://github.com/dlstjd0237/refactorlab.git
cd refactorlab
dotnet run --project src/RefactorTrainer.App -c Release
```

단일 exe 만들기(자체 포함, .NET 설치 없이 실행):

```powershell
dotnet publish src/RefactorTrainer.App -c Release -r win-x64 --self-contained true `
  -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -p:EnableCompressionInSingleFile=true `
  -o publish/standalone
```

---

## 사용법

### 화면

| 위치 | 내용 |
|---|---|
| 왼쪽 | 모드 · 난이도 필터 · 문제 목록, 맨 아래 **AI 출제** |
| 가운데 | 문제 설명, 원본 코드(읽기 전용) · 내 리팩토링(편집), 아래 버튼 |
| 오른쪽 | 결과: AI 점수 → 룰 점수 → 해설·채점 기준 → 모범답안 → 모범답안 대화 |
| 아래 | 진행 상태, 지금 쓰는 AI · 모델 · 로그인 상태 |

다른 문제로 옮겨도 풀던 코드는 문제별로 남아 있습니다(앱을 끄면 사라짐). 채점·대화 중에 문제를 바꾸면 그 요청은 중지됩니다.

### AI 출제

왼쪽 아래에서 출제 팩(기본: 리팩터링 2판), 기법(리팩터링 2판은 6~12장 카탈로그 66개, 또는 무작위), 난이도를 고르고 **문제 만들기**를 누릅니다(1~3분).
AI 가 Unity C# 원본 코드 · 문제 설명 · 채점 기준 · **AI 가 생각한 정답**을 함께 만들고,
`%APPDATA%\RefactorTrainer\challenges\<팩 id>-<날짜>.json` 으로 저장합니다(리팩터링 2판은 `r2-<날짜>.json`). 모드 「<팩 이름> (AI 출제)」에 쌓입니다.

### 출제 팩 추가하기 (스킬처럼)

AI 출제 기준은 **출제 팩**으로 늘릴 수 있습니다. 「리팩터링 2판」은 내장 팩이고, 나머지는 폴더 하나에 `PACK.md` 하나를 넣어 추가합니다(Claude Code 스킬의 `SKILL.md` 와 같은 방식).

```
%APPDATA%\RefactorTrainer\packs\
  solid\PACK.md
  clean-code\PACK.md
```

```markdown
---
name: SOLID 원칙
description: 객체지향 설계 원칙 SOLID 다섯 가지로 문제를 냅니다.
id: solid
---
첫 제목 전까지의 글은 AI 에게 주는 공통 지침입니다.
(어떤 코드를 내야 하는지, 무엇을 감점할지 등)

## 단일 책임 원칙 (SRP)
이 항목으로 문제를 낼 때 AI 가 참고할 설명.

## 개방-폐쇄 원칙 (OCP)
...
```

- 머리말: `name` 은 목록에 보일 이름, `description` 은 모드 설명(선택), `id` 는 문제 Id·파일 이름에 쓰입니다(선택, 없으면 폴더 이름).
- `language` 는 문제 코드 언어(`csharp`, `cpp`, `python`, `java`, `javascript`, `lua` 등, 선택·없으면 C#), `context` 는 코드가 나올 분야(예: `axmol 모바일 게임 클라이언트`, 선택·C# 은 없으면 Unity 게임 클라이언트)입니다. 출제·채점·모범답안 대화가 그 언어로 진행되고, 에디터는 C#·C++·Java·JavaScript/TypeScript·Python 을 색으로 구분합니다(그 밖의 언어는 색 없이).
- `##` 제목 하나가 문제를 낼 항목 하나입니다. 항목을 묶고 싶으면 `##` 를 묶음 이름으로, `###` 를 항목으로 씁니다.
- 지침과 항목 설명은 출제·채점·모범답안 대화에 모두 들어갑니다.
- 설정(⚙) → **출제 팩 폴더**에서 폴더를 열거나 **예시 팩 만들기**로 [`docs/sample-pack/solid/PACK.md`](docs/sample-pack/solid/PACK.md)와 같은 예시를 고른 언어로 만들 수 있습니다.
- 팩을 고친 뒤에는 AI 출제 칸의 ↻ 버튼으로 다시 읽습니다. 읽지 못한 팩은 아래 상태 줄에 이유가 나옵니다.
- 만든 문제는 모드 「<팩 이름> (AI 출제)」에 쌓입니다. 팩을 지워도 이미 만든 문제는 남고, 만들 때의 언어 그대로입니다.
- 코드는 Unity C# 기준입니다(에디터·채점 프롬프트가 C#).

### 채점 · 해설 · 모범답안

- **AI 채점 · 해설** — 원본에서 바뀐 게 있어야 제출됩니다. 점수(0~100)와 잘한 점 · 아쉬운 점 · 해설(해당 기법의 동기와 절차) · 채점 기준을 보여 주고, 이어서 모범답안을 엽니다. 동작이 바뀐 제출은 40점을 넘지 않게 채점합니다.
- **룰 기반 평가** — 내장 문제만. API 없이 정규식 규칙으로 즉시 채점합니다(이것도 원본에서 바뀐 게 있어야 함).
- **모범 답안** — 채점에 성공한 뒤에만 열립니다(먼저 풀어 보도록).
- 내장 문제는 이미 정답이 있으므로 AI 는 채점·해설만 합니다.

### 모범답안 대화

모범답안 아래 입력칸에 이상한 점을 적으면 AI 가 검토합니다. 맞으면 고친 코드를 모범답안에 반영하고 바로 저장합니다(틀린 지적이면 이유를 설명하고 그대로 둡니다).
AI 가 예시로 보여 주는 코드는 대화에만 남고, 모범답안을 고칠 때만 따로 표시한 전체 코드로 바꿉니다.
내장 문제의 모범답안을 고치면 같은 Id 의 JSON 이 저장 폴더에 생기고, 다음 실행부터 그 답을 씁니다.

### 문제 삭제 · 모범답안 되돌리기

저장 파일이 있는 문제는 제목 옆에 🗑 버튼이 보입니다. AI 가 만든 문제면 **문제 삭제**, 내장 문제면 **원래 모범답안으로 되돌리기**입니다(확인 창을 거침).

### 설정 (⚙)

- **언어** — English(기본) · 한국어 · 简体中文 · 日本語. 화면, 내장 문제, AI 답변에 모두 적용되며 바꾸면 앱을 다시 시작합니다.
- **AI** — Claude Code / Codex, 로그인 상태 확인, [로그인 창 열기]
- **모델 · Effort(생각 강도)** — 로그인된 CLI 에서 모델 목록과 모델별 effort 단계(low ~ max)를 가져옵니다. 비우면 CLI 기본값. effort 가 높을수록 꼼꼼하지만 느립니다.
- **테마** — Windows 설정 따라가기 / 라이트 / 다크
- **문제 저장 폴더** — AI 가 만든 문제와 고친 모범답안. 직접 만든 `*.json` 을 넣어도 함께 로드됩니다(스키마: [`docs/sample-challenge.json`](docs/sample-challenge.json), `rules[].kind` = `addGoodPattern` · `removeAntiPattern` · `replace`).

설정은 `%APPDATA%\RefactorTrainer\settings.json` 에 저장됩니다.

### 코드 에디터

[AvalonEdit](https://github.com/icsharpcode/AvalonEdit) 기반: C# 구문 강조(VS Code Dark+/Light+ 색), 줄 번호, 자동완성(입력 시 자동 또는 **Ctrl+Space** — C# 키워드 + Unity API + 현재 코드 식별자).

---

## 내장 챌린지 (5개 모드 · 22개)

| 모드 | 챌린지 | 난이도 |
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

---

## 구성

| 프로젝트 | 역할 |
|---|---|
| `RefactorTrainer.Core` | 챌린지 데이터·저장, 룰 기반 평가기, AI 출제·채점·모범답안 대화(`AiTrainer`), 리팩터링 2판 카탈로그, 출제 팩(`TrainingPacks`), 설정. WPF 비의존. |
| `RefactorTrainer.App` | WPF 데스크톱 UI (MVVM, [WPF-UI](https://github.com/lepoco/wpfui) Fluent 테마, [MdXaml](https://github.com/whistyun/MdXaml) 마크다운). |
| `RefactorTrainer.SelfTest` | 내장 챌린지 룰 검증 + 가짜 AI 답으로 출제·채점·모범답안 수정·저장, 출제 팩 읽기·프롬프트 검증. |
| `external/AgentCli.Extensions.AI` | 로그인된 Claude Code·Codex CLI 를 `IChatClient` 로 쓰는 라이브러리(소스 포함, MIT). |

### 자체 점검

```powershell
# 룰 무결성 + AI 출제·채점·저장 검증 (AI 호출 없음)
dotnet run --project src/RefactorTrainer.SelfTest

# 앱 시작 무결성 검증 (창 구성·렌더 후 즉시 종료, exit 0이면 정상)
dotnet run --project src/RefactorTrainer.App -- --smoke
```

---

## 평가 원리 메모

- **룰 기반**은 빠르고 결정적이지만 "정해진 포인트"만 봅니다. 정규식 휴리스틱이라 의도는 같아도 표현이 다르면 놓칠 수 있습니다.
- **AI 채점**은 자유로운 리팩토링도 맥락으로 이해하고 회귀·트레이드오프까지 짚지만, 같은 제출도 몇 점씩 달라질 수 있고 한 번에 20~60초 걸립니다.
- 두 방식을 함께 보면 "객관적 체크리스트 + 전문가 리뷰"를 동시에 얻습니다.

---

## 라이선스

[MIT](LICENSE) © 2026 dlstjd0237. 포함된 `external/AgentCli.Extensions.AI` 도 MIT 입니다.
