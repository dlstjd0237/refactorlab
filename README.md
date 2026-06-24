# RefactorTrainer — Unity/axmol 리팩토링 트레이너

게임 클라이언트 개발자(Unity C# / axmol C++)가 **최적화**와 **코드 가독성·구조** 실력을 기르도록 만든 데스크톱 훈련 프로그램입니다.

흐름은 단순합니다:

1. **모드 선택** — 최적화 / 가독성 / 구조(설계) / 안전성·버그 / 자료구조·메모리
2. 프로그램이 **리팩토링 전 원본 코드**를 보여줌
3. 유저가 오른쪽 에디터에서 **직접 리팩토링** 후 **제출**
4. 프로그램이 **채점** — 무엇이 좋았고, 무엇이 부족했으며, **왜(원리)** 더 좋은지 해설

평가는 두 가지를 함께 제공합니다.

- **룰 기반 평가 (오프라인)** — API 키 없이 즉시. 각 챌린지의 핵심 포인트를 정규식으로 검사해 점수·통과/실패·원리 해설을 보여줍니다.
- **Claude 심화 평가 (선택)** — ANTHROPIC API 키가 있으면 Claude가 제출 코드를 시니어 리뷰어처럼 자유 평가하고 원리를 설명합니다.

---

## 실행 파일 (.exe)

`publish/standalone/RefactorTrainer.exe` — **자체 포함(self-contained) 단일 실행 파일**입니다(약 69 MB).
.NET 설치 없이 더블클릭으로 바로 실행됩니다. 다른 PC로 복사해도 동작합니다(Windows x64).

## 빌드 & 실행

요구사항: .NET 8 SDK (Windows). WPF 앱이라 Windows 전용입니다.

```powershell
# 솔루션 빌드
dotnet build RefactorTrainer.slnx -c Release

# 앱 실행
dotnet run --project src/RefactorTrainer.App -c Release

# 단일 exe 다시 만들기 (자체 포함)
dotnet publish src/RefactorTrainer.App -c Release -r win-x64 --self-contained true `
  -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -p:EnableCompressionInSingleFile=true `
  -o publish/standalone
```

또는 Visual Studio / Rider에서 `RefactorTrainer.slnx`를 열고 `RefactorTrainer.App`을 시작 프로젝트로 실행하세요.

### 코드 에디터 (IDE 스타일)

리팩토링 에디터는 [AvalonEdit](https://github.com/icsharpcode/AvalonEdit) 기반입니다.

- **구문 강조(syntax highlighting)** — C# 문법 색상. 원본/모범답안 뷰에도 적용.
- **줄 번호** 표시.
- **자동완성** — 글자를 입력하면 자동으로, 또는 **Ctrl+Space** 로 호출. C# 키워드 + 자주 쓰는 Unity API(`GetComponent`, `sqrMagnitude`, `MonoBehaviour` 등) + 현재 코드의 식별자를 제안하며, 일부 항목은 설명/팁을 함께 보여줍니다.

---

## 사용법

1. 상단에서 **모드**·**챌린지**·**난이도 필터**(전체/Easy/Medium/Hard)를 고릅니다.
2. 가운데 왼쪽 **원본 코드(읽기 전용)** 를 참고해, 오른쪽 **내 리팩토링** 에디터에서 코드를 고칩니다.
3. 하단 버튼:
   - **🎲 랜덤** — 난이도 필터를 존중하며 전체 챌린지 중 하나를 무작위로 골라 바로 로드(모드도 자동 전환).
   - **✓ 룰 기반 평가** — 즉시 채점(오프라인).
   - **🤖 Claude 평가** — Claude가 심화 평가(API 키 필요).
   - **📘 모범 답안 보기/숨기기** — 참고용 모범 답안 토글.
   - **↺ 원본으로 리셋** — 에디터를 원본 코드로 되돌림.
4. 오른쪽 **평가 결과** 패널에서 점수 / ✅잘한 점 / ⚠️놓친 점 / 💡원리 / 🤖Claude 평가를 확인합니다.

### Claude 심화 평가 설정

`⚙ 설정` 창에서 **ANTHROPIC API 키**와 **모델 ID**(기본 `claude-opus-4-8`)를 입력합니다.

- 키는 `%APPDATA%\RefactorTrainer\settings.json`에 **평문 저장**됩니다. 공용 PC라면 키를 비워 두고 환경변수 `ANTHROPIC_API_KEY`를 쓰세요(설정값이 비면 환경변수로 폴백).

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

## 사용자 챌린지 추가

`설정 → 사용자 챌린지 폴더 → 폴더 열기` 로 열리는 폴더(`%APPDATA%\RefactorTrainer\challenges`)에
`*.json` 파일을 넣으면 내장 챌린지와 함께 로드됩니다. 한 파일에 객체 하나 또는 배열 모두 가능합니다.

스키마와 예시는 [`docs/sample-challenge.json`](docs/sample-challenge.json)을 참고하세요.

`rules[].kind` 값: `addGoodPattern`(권장 패턴이 있으면 통과), `removeAntiPattern`(안티패턴이 없으면 통과), `replace`(권장 패턴이 있고 안티패턴이 없어야 통과).

---

## 구성

| 프로젝트 | 역할 |
|---|---|
| `RefactorTrainer.Core` | 챌린지 데이터, 룰 기반 평가기, Claude API 클라이언트, 설정. WPF 비의존 → 재사용·테스트 가능. 외부 NuGet 의존성 0. |
| `RefactorTrainer.App` | WPF 데스크톱 UI (MVVM). |
| `RefactorTrainer.SelfTest` | 모든 내장 챌린지의 룰이 "모범답안=100점 / 원본=저점"을 만족하는지 기계 검증. |

### 자체 점검

```powershell
# 룰 정규식 무결성 검증 (모범답안 100점 / 원본 저점)
dotnet run --project src/RefactorTrainer.SelfTest

# 앱 시작 무결성 검증 (창 구성·렌더 후 즉시 종료, exit 0이면 정상)
dotnet run --project src/RefactorTrainer.App -- --smoke
```

---

## 평가 원리 메모

- **룰 기반**은 빠르고 결정적이지만 "정해진 포인트"만 봅니다. 정규식 휴리스틱이라 의도는 같아도 표현이 다르면 놓칠 수 있습니다 — 그래서 보조로 Claude 평가를 둡니다.
- **Claude 평가**는 자유로운 리팩토링도 맥락으로 이해하고 회귀·트레이드오프까지 짚지만, API 호출 비용/지연이 있습니다.
- 두 방식을 함께 보면 "객관적 체크리스트 + 전문가 리뷰"를 동시에 얻습니다.
