using Microsoft.Extensions.AI;
using RefactorTrainer.Core.Models;
using RefactorTrainer.Core.Services;

// 출제 팩(PACK.md) 읽기와, 팩 기준 출제·채점 프롬프트를 AI 호출 없이 검증한다.
internal static class PackChecks
{
    private sealed class FakeChat(string answer) : IChatClient
    {
        public string LastPrompt { get; private set; } = "";
        public string LastInstructions { get; private set; } = "";

        public Task<ChatResponse> GetResponseAsync(IEnumerable<ChatMessage> messages, ChatOptions? options = null, CancellationToken cancellationToken = default)
        {
            LastPrompt = string.Join("\n", messages.Select(m => m.Text));
            LastInstructions = options?.Instructions ?? "";
            return Task.FromResult(new ChatResponse(new ChatMessage(ChatRole.Assistant, answer)));
        }

        public IAsyncEnumerable<ChatResponseUpdate> GetStreamingResponseAsync(IEnumerable<ChatMessage> messages, ChatOptions? options = null, CancellationToken cancellationToken = default)
            => throw new NotSupportedException();

        public object? GetService(Type serviceType, object? serviceKey = null) => null;

        public void Dispose() { }
    }

    private static int _failures;

    private static void Check(bool ok, string name)
    {
        Console.WriteLine($"[{(ok ? "PASS" : "FAIL")}] {name}");
        if (!ok) _failures++;
    }

    private static bool ThrowsFormat(Action action)
    {
        try { action(); return false; }
        catch (FormatException) { return true; }
    }

    public static async Task<int> RunAsync()
    {
        Console.WriteLine("\n출제 팩 검증\n");

        // 예시 팩: ## 가 항목, 첫 제목 전 글이 지침.
        var sample = TrainingPacks.Parse(TrainingPacks.SampleMarkdown, "solid");
        Check(sample.Id == "solid" && sample.Name == "SOLID 원칙" && sample.Techniques.Count == 5
              && sample.Mode == ModeInfo.PackPrefix + "solid", "팩: 예시 PACK.md 의 이름·항목 5개·모드");
        Check(sample.Guidelines.Contains("MonoBehaviour") && !sample.Guidelines.Contains("## ")
              && sample.Techniques[0].KoreanName == "단일 책임 원칙 (SRP)" && sample.Techniques[0].Details.Contains("PlayerController"),
            "팩: 지침과 항목 설명을 나눠 읽음");

        // ### 를 쓰면 ## 는 묶음. 코드 블록 안의 # 는 제목이 아님. CRLF·BOM 도 읽음.
        var grouped = TrainingPacks.Parse(
            "﻿---\r\nname: 클린 코드\r\nid: Clean Code!\r\n---\r\n공통 지침\r\n## 이름\r\n### 의도를 드러내는 이름\r\n설명 A\r\n```csharp\r\n## 코드 안 주석\r\n```\r\n### 검색하기 쉬운 이름\r\n## 함수\r\n### 작게 만들기\r\n",
            "folder");
        Check(grouped.Id == "clean-code" && grouped.Techniques.Count == 3
              && grouped.Techniques[0].Chapter == "이름" && grouped.Techniques[2].Chapter == "함수"
              && grouped.Techniques[0].Details.Contains("## 코드 안 주석"), "팩: ### 항목·## 묶음, 코드 블록 무시, id 정리");

        var notes = TrainingPacks.Parse("## 이름\n이름 묶음 설명\n### 작게 만들기\n## 함수\n### 작게 만들기\n함수 설명", "x");
        Check(notes.Guidelines == "" && notes.Techniques[0].Details.Contains("이름 묶음 설명") && !notes.Techniques[1].Details.Contains("이름 묶음 설명")
              && notes.Techniques[0].DisplayName != notes.Techniques[1].DisplayName, "팩: 묶음 설명은 그 묶음에만, 같은 항목 이름은 묶음으로 구분");
        Check(TrainingPacks.Parse("---\n---\n## a", "빈 머리말").Name == "빈 머리말", "팩: 빈 머리말(---\\n---)도 읽음");

        var noHeader = TrainingPacks.Parse("## 항목 하나\n설명", "내 팩");
        Check(noHeader.Name == "내 팩" && noHeader.Id == "내-팩" && noHeader.Techniques.Count == 1, "팩: 머리말이 없으면 폴더 이름을 씀");
        Check(ThrowsFormat(() => TrainingPacks.Parse("---\nname: 빈 팩\n---\n지침만 있음", "x")), "팩: 항목이 없으면 FormatException");
        Check(ThrowsFormat(() => TrainingPacks.Parse("---\nid: refactoring2\n---\n## a", "x")), "팩: 내장 팩 id 는 쓸 수 없음");
        Check(ThrowsFormat(() => TrainingPacks.Parse("---\nname: 안 닫힘\n## a", "x")), "팩: 머리말이 안 닫히면 FormatException");

        // 폴더 읽기: 내장 팩이 맨 앞, 깨진 팩·겹치는 id 는 이유와 함께 건너뜀, 모드 목록에 반영.
        var folder = Path.Combine(Path.GetTempPath(), "refactortrainer-packs-" + Guid.NewGuid().ToString("N"));
        try
        {
            TrainingPacks.CreateSample(folder);
            Directory.CreateDirectory(Path.Combine(folder, "broken"));
            File.WriteAllText(Path.Combine(folder, "broken", TrainingPacks.FileName), "지침만 있고 항목 없음");
            Directory.CreateDirectory(Path.Combine(folder, "solid-copy"));
            File.WriteAllText(Path.Combine(folder, "solid-copy", TrainingPacks.FileName), "---\nid: solid\n---\n## a");
            Directory.CreateDirectory(Path.Combine(folder, "no-pack-file"));

            var errors = new List<string>();
            var packs = TrainingPacks.Load(folder, errors);
            Check(packs.Count == 2 && packs[0].IsBuiltIn && packs[1].Id == "solid", "팩 폴더: 내장 팩 + 예시 팩");
            Check(errors.Count == 2 && errors.Any(e => e.StartsWith("broken")) && errors.Any(e => e.Contains("겹칩니다")),
                "팩 폴더: 깨진 팩·겹치는 id 는 이유와 함께 건너뜀");
            Check(ChallengeRepository.LoadBuiltIn().Modes.Contains(sample.Mode)
                  && ModeInfo.DisplayName(sample.Mode) == "SOLID 원칙 (AI 출제)", "모드: 팩 모드가 비어 있어도 목록에 보임");
            Check(ModeInfo.DisplayName("pack:gone") == "gone (팩 없음)", "모드: 팩이 사라진 문제도 이름표가 있음");

            // 팩 기준 출제: 모드·Id·지침·항목 설명이 들어감.
            var technique = sample.Techniques[1];
            var chat = new FakeChat("""
                {"title": "무기 switch", "summary": "OCP", "description": "설명", "beforeCode": "class A { }",
                 "referenceSolution": "class B { }", "rubric": "동작 보존 30"}
                """);
            var challenge = await new AiTrainer(chat, null).GenerateAsync(sample, technique, "Medium", ["기존"]);
            Check(challenge.Mode == sample.Mode && challenge.Id.StartsWith("solid-") && challenge.Theme == technique.DisplayName,
                "팩 출제: 모드·Id·항목을 팩에서 채움");
            Check(chat.LastPrompt.Contains("SOLID 원칙") && chat.LastPrompt.Contains(technique.KoreanName)
                  && chat.LastPrompt.Contains("switch 문에 case") && !chat.LastPrompt.Contains("리팩터링 2판"),
                "팩 출제: 프롬프트에 팩 이름·항목 설명, 리팩터링 2판 언급 없음");
            Check(chat.LastInstructions.Contains("작은 클래스와 인터페이스만 잔뜩"), "팩 출제: 팩 지침을 AI 지시문에 넣음");

            // 팩 문제 채점·대화도 같은 팩 기준.
            var grader = new FakeChat("""{"score": 80, "summary": "좋음"}""");
            await new AiTrainer(grader, null).GradeAsync(challenge, "class C { }");
            Check(grader.LastPrompt.Contains("출제 팩 「SOLID 원칙」") && grader.LastPrompt.Contains("switch 문에 case")
                  && grader.LastInstructions.Contains("작은 클래스와 인터페이스만 잔뜩"), "팩 채점: 팩 지침·항목 설명을 근거로");
            var reviser = new FakeChat("지금 답이 맞습니다.");
            await new AiTrainer(reviser, null).ReviseSolutionAsync(challenge, [new ChatMessage(ChatRole.User, "이상해요")]);
            Check(reviser.LastInstructions.Contains("작은 클래스와 인터페이스만 잔뜩"), "팩 모범답안 대화: 팩 지침 사용");

            // 언어·분야는 팩이 정한다: C++ 팩이면 지시문·코드 블록·모범답안 수정 모두 C++.
            var cppPack = TrainingPacks.Parse("---\nname: 클린 코드 C++\nlanguage: C++\ncontext: axmol 모바일 게임 클라이언트\n---\n## 함수 작게", "cpp");
            Check(cppPack.CodeLanguage == "cpp" && cppPack.Context == "axmol 모바일 게임 클라이언트" && sample.CodeLanguage == CodeLanguages.CSharp,
                "팩 언어: language: C++ → cpp, 없으면 C#");
            var cppChat = new FakeChat("""{"title": "t", "beforeCode": "int f();", "referenceSolution": "int g();"}""");
            var cppChallenge = await new AiTrainer(cppChat, null).GenerateAsync(cppPack, cppPack.Techniques[0], "Easy", []);
            Check(cppChallenge.CodeLanguage == "cpp" && cppChat.LastPrompt.Contains("코드: C++ (axmol") && !cppChat.LastInstructions.Contains("Unity")
                  && cppChat.LastInstructions.Contains("C++ 언어로 axmol"), "팩 언어: 출제 지시문이 C++·axmol 기준, Unity 언급 없음");
            var cppGrader = new FakeChat("""{"score": 70}""");
            await new AiTrainer(cppGrader, null).GradeAsync(cppChallenge, "int h();");
            Check(cppGrader.LastPrompt.Replace("\r", "").Contains("```cpp\nint h();") && !cppGrader.LastPrompt.Contains("```csharp"),
                "팩 언어: 채점 코드 블록도 cpp");
            var cppRevision = await new AiTrainer(new FakeChat("고쳤습니다.\n```cpp solution\nint k();\n```"), null)
                .ReviseSolutionAsync(cppChallenge, [new ChatMessage(ChatRole.User, "고쳐 주세요")]);
            Check(cppRevision.RevisedCode == "int k();\n", "팩 언어: ```cpp solution 블록도 모범답안 수정으로 받음");

            // 목록에 없는 여러 단어 언어도 코드 블록 표시는 한 단어라 모범답안 수정을 받음.
            var unrealPack = TrainingPacks.Parse("---\nlanguage: Unreal  C++\n---\n## a", "unreal");
            var unrealRevision = await new AiTrainer(new FakeChat("```unreal-c++ solution\nint u();\n```"), null)
                .ReviseSolutionAsync(new Challenge { Mode = unrealPack.Mode, CodeLanguage = unrealPack.CodeLanguage }, []);
            Check(unrealPack.CodeLanguage == "unreal-c++" && unrealRevision.RevisedCode == "int u();\n", "팩 언어: 'Unreal  C++' → unreal-c++, solution 블록 받음");

            // 직접 쓴 문제 JSON 의 "C++"·null 도 정리해서 씀(C++ 팩이 폴더에 있을 때 팩 분야 유지).
            Directory.CreateDirectory(Path.Combine(folder, "cpp"));
            File.WriteAllText(Path.Combine(folder, "cpp", TrainingPacks.FileName), "---\nname: 클린 코드 C++\nlanguage: C++\ncontext: axmol 모바일 게임 클라이언트\n---\n## 함수 작게");
            TrainingPacks.Load(folder);
            var handWritten = new FakeChat("""{"score": 70}""");
            await new AiTrainer(handWritten, null).GradeAsync(new Challenge { Mode = cppChallenge.Mode, Theme = cppChallenge.Theme, CodeLanguage = "C++" }, "x");
            Check(handWritten.LastPrompt.Contains("```cpp") && handWritten.LastInstructions.Contains("C++ 언어로 axmol"), "문제 언어 'C++' → cpp, 팩 분야 유지");
            var nullLanguage = new FakeChat("""{"score": 70}""");
            await new AiTrainer(nullLanguage, null).GradeAsync(new Challenge { CodeLanguage = null! }, "x");
            Check(nullLanguage.LastPrompt.Contains("```csharp"), "문제 언어 null → C#");

            // 내장 리팩터링 2판은 예전과 같은 기준.
            var r2 = new FakeChat("""{"score": 50, "summary": "보통"}""");
            await new AiTrainer(r2, null).GradeAsync(new Challenge { Mode = ModeInfo.Refactoring2, Theme = "함수 추출하기 (Extract Function)" }, "x");
            Check(r2.LastPrompt.Contains("「리팩터링 2판」 기법") && r2.LastInstructions.Contains("리팩터링 2판"),
                "내장 팩: 리팩터링 2판 기준 그대로");
        }
        finally
        {
            Directory.Delete(folder, recursive: true);
            TrainingPacks.Load(null); // 다른 검증에 팩이 남지 않게
        }

        return _failures;
    }
}
