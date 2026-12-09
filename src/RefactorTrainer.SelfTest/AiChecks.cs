using Microsoft.Extensions.AI;
using RefactorTrainer.Core.Models;
using RefactorTrainer.Core.Services;

// AI 없이 정해 둔 답을 돌려주는 가짜 클라이언트로 출제·채점·모범답안 수정·저장을 검증한다.
internal static class AiChecks
{
    private sealed class FakeChat(string answer) : IChatClient
    {
        public List<ChatMessage> LastMessages { get; } = new();
        public ChatOptions? LastOptions { get; private set; }

        public Task<ChatResponse> GetResponseAsync(IEnumerable<ChatMessage> messages, ChatOptions? options = null, CancellationToken cancellationToken = default)
        {
            LastMessages.Clear();
            LastMessages.AddRange(messages);
            LastOptions = options;
            return Task.FromResult(new ChatResponse(new ChatMessage(ChatRole.Assistant, answer)));
        }

        public IAsyncEnumerable<ChatResponseUpdate> GetStreamingResponseAsync(IEnumerable<ChatMessage> messages, ChatOptions? options = null, CancellationToken cancellationToken = default)
            => throw new NotSupportedException();

        public object? GetService(Type serviceType, object? serviceKey = null) => null;

        public void Dispose() { }
    }

    private static int _failures;

    private static async Task<bool> Throws(Func<Task> action)
    {
        try { await action(); return false; }
        catch (AiAnswerFormatException) { return true; }
    }

    private static void Check(bool ok, string name)
    {
        Console.WriteLine($"[{(ok ? "PASS" : "FAIL")}] {name}");
        if (!ok) _failures++;
    }

    public static async Task<int> RunAsync()
    {
        Console.WriteLine("\nAI 출제·채점·저장 검증\n");
        var technique = RefactoringCatalog.All.First(t => t.EnglishName == "Extract Function");

        Check(RefactoringCatalog.All.Select(t => t.EnglishName).Distinct().Count() == RefactoringCatalog.All.Count,
            "리팩터링 2판 기법 이름이 겹치지 않음");

        // 출제: 코드 블록·앞 글이 붙은 JSON 도 읽는다.
        var generated = new FakeChat("""
            문제를 만들었습니다.
            ```json
            {"title": "보스 보상 계산", "summary": "긴 함수", "description": "설명", "beforeCode": "class A { void F() { } }",
             "referenceSolution": "class A { void F() { G(); } void G() { } }", "rubric": "함수 추출 100점"}
            ```
            """);
        var challenge = await new AiTrainer(generated, "my-model", "high").GenerateAsync(technique, "Easy", new[] { "기존 문제" });
        Check(challenge.Title == "보스 보상 계산" && challenge.ReferenceSolution.Contains("G()"), "출제: JSON 답을 문제로 읽음");
        Check(challenge.Mode == ModeInfo.Refactoring2 && challenge.Id.StartsWith("r2-") && challenge.Difficulty == "Easy"
              && challenge.Theme == technique.DisplayName, "출제: 모드·Id·난이도·기법을 코드에서 채움");
        Check(generated.LastOptions?.ModelId == "my-model" && (string?)generated.LastOptions.AdditionalProperties?["effort"] == "high",
            "출제: 설정한 모델·effort 를 넘김");
        Check(generated.LastMessages[0].Text.Contains("기존 문제") && generated.LastMessages[0].Text.Contains("함수 추출하기"),
            "출제: 기법 이름과 기존 문제 제목을 프롬프트에 넣음");

        // 형식이 틀린 답은 알아볼 수 있는 오류로.
        bool threw = false;
        try { await new AiTrainer(new FakeChat("죄송합니다, 만들 수 없습니다."), null).GenerateAsync(technique, "Easy", []); }
        catch (AiAnswerFormatException) { threw = true; }
        Check(threw, "출제: JSON 이 아닌 답은 AiAnswerFormatException");

        // 채점: 점수는 0~100 으로 자름.
        var grade = await new AiTrainer(new FakeChat("""
            {"score": 140, "summary": "좋음", "good": ["추출함"], "missing": [], "explanation": "## 원리"}
            """), null).GradeAsync(challenge, "class A { }");
        Check(grade.Score == 100 && grade.Good.Count == 1 && grade.Explanation == "## 원리", "채점: JSON 읽기 + 점수 0~100");
        var sparse = await new AiTrainer(new FakeChat("""{"score": 30, "summary": "부족"}"""), null).GradeAsync(challenge, "class A { }");
        Check(sparse.Good.Count == 0 && sparse.Missing.Count == 0 && sparse.Explanation == "", "채점: 목록이 빠진 답도 빈 목록으로");
        Check(await Throws(() => new AiTrainer(new FakeChat("""{"summary": "점수 없음"}"""), null).GradeAsync(challenge, "class A { }")),
            "채점: 점수가 없는 답은 AiAnswerFormatException");
        Check(await Throws(() => new AiTrainer(new FakeChat("""{"beforeCode": "class A { }", "referenceSolution": "class A { }"}"""), null)
            .GenerateAsync(technique, "Easy", [])), "출제: 제목이 없는 문제는 AiAnswerFormatException");

        // 모범답안 대화: ```csharp solution 블록만 수정본, 예시 코드 블록은 대화에 남김.
        var conversation = new List<ChatMessage> { new(ChatRole.User, "G 이름이 별로예요") };
        var revised = await new AiTrainer(new FakeChat(
                "맞습니다. 예를 들면\n```csharp\nPay();\n```\n고친 답:\n```csharp solution\nclass A { void F() { Pay(); } void Pay() { } }\n```"), null)
            .ReviseSolutionAsync(challenge, conversation);
        Check(revised.RevisedCode == "class A { void F() { Pay(); } void Pay() { } }\n" && !revised.Reply.Contains("solution")
              && revised.Reply.Contains("```csharp\nPay();"), "모범답안 대화: solution 블록만 수정본으로, 예시 코드는 대화에 남김");
        var example = await new AiTrainer(new FakeChat("이렇게 쓰면 됩니다.\n```csharp\nPay();\n```"), null)
            .ReviseSolutionAsync(challenge, conversation);
        Check(example.RevisedCode is null, "모범답안 대화: 예시 코드 블록은 모범답안을 덮지 않음");
        var kept = await new AiTrainer(new FakeChat("지금 이름이 더 낫습니다."), null).ReviseSolutionAsync(challenge, conversation);
        Check(kept.RevisedCode is null, "모범답안 대화: 코드 블록 없으면 수정 안 함");

        // 저장: 만든 문제는 다시 읽히고, 내장 문제와 같은 Id 면 내장 문제를 대신한다.
        var folder = Path.Combine(Path.GetTempPath(), "refactortrainer-selftest-" + Guid.NewGuid().ToString("N"));
        try
        {
            ChallengeRepository.Save(challenge, folder);
            var builtIn = BuiltInChallenges.All[0];
            ChallengeRepository.Save(builtIn, folder);
            var overridden = ChallengeRepository.LoadFile(Path.Combine(folder, builtIn.Id + ".json"))[0];
            overridden.ReferenceSolution = "// 고친 모범답안";
            ChallengeRepository.Save(overridden, folder);

            var repo = ChallengeRepository.LoadWithUserChallenges(folder);
            Check(repo.Challenges.Any(c => c.Id == challenge.Id && c.BeforeCode == challenge.BeforeCode), "저장: 만든 문제를 다시 읽음");
            var loaded = repo.Challenges.Where(c => c.Id == builtIn.Id).ToList();
            Check(loaded.Count == 1 && loaded[0].ReferenceSolution == "// 고친 모범답안" && loaded[0].Rules.Count == builtIn.Rules.Count,
                "저장: 같은 Id 는 내장 문제를 대신함(규칙 유지)");
            Check(repo.Challenges[0].Id == builtIn.Id, "저장: 대신한 문제도 목록 순서는 그대로");
            var original = builtIn.ReferenceSolution;
            ChallengeRepository.LoadWithUserChallenges(null).Challenges[0].ReferenceSolution = "// 화면에서 고침";
            Check(BuiltInChallenges.All[0].ReferenceSolution == original, "저장: 불러온 문제를 고쳐도 내장 원본은 그대로(되돌리기 가능)");
            Check(repo.Modes.Contains(ModeInfo.Refactoring2) &&
                  ChallengeRepository.LoadBuiltIn().Modes.Contains(ModeInfo.Refactoring2), "모드: AI 출제 모드는 비어 있어도 보임");
        }
        finally
        {
            Directory.Delete(folder, recursive: true);
        }

        return _failures;
    }
}
