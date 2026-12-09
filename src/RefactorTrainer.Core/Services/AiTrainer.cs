using System.Text.Json;
using System.Text.RegularExpressions;
using Microsoft.Extensions.AI;
using RefactorTrainer.Core.Localization;
using RefactorTrainer.Core.Models;

namespace RefactorTrainer.Core.Services;

public sealed class AiAnswerFormatException(string message) : Exception(message);

/// <summary>Reply 는 대화창에 보일 글(수정본 코드 블록은 뺌), RevisedCode 는 고친 전체 코드(없으면 null).</summary>
public sealed record SolutionRevision(string Reply, string? RevisedCode);

/// <summary>출제 팩(기본: 리팩터링 2판) 기준으로 AI 가 문제를 내고, 채점·해설하고, 모범답안을 함께 고친다.</summary>
public sealed class AiTrainer(IChatClient chat, string? modelId, string? effort = null)
{
    private static readonly JsonSerializerOptions JsonOptions = new() { PropertyNameCaseInsensitive = true };
    /// <summary>모범답안 수정본만 ```&lt;언어&gt; solution 으로 받는다(예시 코드 블록이 모범답안을 덮지 않게).</summary>
    private static readonly Regex SolutionBlock = new(@"```[ \t]*[\w#+.-]*[ \t]+solution[ \t]*\r?\n([\s\S]*?)```", RegexOptions.IgnoreCase);

    private sealed record GradeAnswer(int? Score, string? Summary, List<string>? Good, List<string>? Missing, string? Explanation);

    /// <summary>AI 가 답할 언어(설정의 UI 언어). 지시문은 한국어라도 답은 이 언어로.</summary>
    private static string LanguageRule =>
        Loc.Current == Loc.Korean
            ? "모든 설명은 한국어로 합니다."
            : $"모든 설명(문제 제목·요약·설명·채점 기준·해설·대화)과 코드 주석은 {Loc.CurrentInfo.EnglishName}({Loc.CurrentInfo.NativeName})로 씁니다. "
              + $"이 지시문이 한국어여도 답은 {Loc.CurrentInfo.EnglishName}로 합니다. (Write every answer in {Loc.CurrentInfo.EnglishName}.)";

    /// <summary>코드 언어·분야는 팩이 정한다(문제는 만들 때의 언어로, 팩이 사라졌으면 그 언어의 기본 분야로).</summary>
    private static string PersonaFor(TrainingPack pack, string codeLanguage)
    {
        var context = pack.CodeLanguage == codeLanguage ? pack.Context : TrainingPack.DefaultContext(codeLanguage);
        var developer = $"{CodeLanguages.Name(codeLanguage)} 언어로 {context} 코드를 다루는 시니어 개발자이자 리팩터링 코치";
        return pack.IsBuiltIn
            ? $"""
              당신은 마틴 파울러 「리팩터링 2판」을 깊이 이해하는, {developer}입니다.
              {LanguageRule} 책의 예제 코드를 그대로 옮기지 말고, 책의 기법(동기·절차)을 {context} 코드에 적용한 새 코드를 씁니다.
              """
            : $"""
              당신은 {developer}입니다.
              {LanguageRule} 출처가 있는 기준이라도 원문 예제 코드를 그대로 옮기지 말고, {context} 코드에 적용한 새 코드를 씁니다.
              이번 문제는 출제 팩 「{pack.Name}」 기준입니다.
              """
              + (string.IsNullOrWhiteSpace(pack.Guidelines) ? "" : $"\n아래는 이 팩을 만든 사람이 정한 지침입니다.\n\n{pack.Guidelines}");
    }

    /// <summary>문제를 만든 팩(내장 모드 문제나 팩이 사라진 문제는 리팩터링 2판).</summary>
    private static TrainingPack PackFor(Challenge challenge) =>
        ModeInfo.FindPack(challenge.Mode) ?? TrainingPacks.Refactoring2;

    private static string TechniqueDetails(TrainingPack pack, string? theme) =>
        pack.Techniques.FirstOrDefault(t => t.DisplayName == theme)?.Details ?? "";

    public Task<Challenge> GenerateAsync(RefactoringTechnique technique, string difficulty,
        IEnumerable<string> existingTitles, CancellationToken ct = default) =>
        GenerateAsync(TrainingPacks.Refactoring2, technique, difficulty, existingTitles, ct);

    public async Task<Challenge> GenerateAsync(TrainingPack pack, RefactoringTechnique technique, string difficulty,
        IEnumerable<string> existingTitles, CancellationToken ct = default)
    {
        var target = pack.IsBuiltIn
            ? $"「리팩터링 2판」의 '{technique.DisplayName}'({technique.Chapter}) 기법을 연습하는 문제를 하나 만드세요."
            : $"출제 팩 「{pack.Name}」의 '{technique.DisplayName}'" + (technique.Chapter == pack.Name ? "" : $"({technique.Chapter})")
              + " 항목을 연습하는 리팩터링 문제를 하나 만드세요."
              + (string.IsNullOrWhiteSpace(technique.Details) ? "" : $"\n\n## 이 항목의 설명\n{technique.Details}");
        var solutionRule = pack.IsBuiltIn
            ? "이 기법을 책의 절차대로 적용한 결과이며"
            : "이 항목의 설명과 팩 지침대로 고친 결과이며";
        var prompt =
            $$"""
            {{target}}

            조건:
            - 난이도: {{difficulty}} (Easy = 30줄 안팎·한 번 적용, Medium = 40~70줄·관련 기법 1~2개 함께, Hard = 70~120줄·여러 단계)
            - 코드: {{CodeLanguages.Name(pack.CodeLanguage)}} ({{pack.Context}}에 실제로 있을 법한 코드). 컴파일 가능한 완결된 코드.
            - beforeCode 에는 이 기법이 필요한 코드 냄새가 분명히 있어야 합니다. 주석으로 답을 알려 주지 마세요.
            - referenceSolution 은 {{solutionRule}}, 동작은 beforeCode 와 같아야 합니다.
            - description 에는 상황, 무엇이 불편한지(코드 냄새), 리팩터링 목표를 씁니다. 기법 이름은 밝혀도 되지만 정답 코드는 쓰지 마세요.
            - rubric 에는 채점 항목을 배점(합계 100)과 함께 줄마다 씁니다. 제출 코드만 보고 판단할 수 있는 항목만 쓰고(설명문·주석 요구 금지), '동작 보존' 항목을 반드시 넣습니다.
            - 이미 있는 문제와 겹치지 않게: {{string.Join(", ", existingTitles.DefaultIfEmpty("(없음)"))}}

            아래 JSON 객체 하나만 답하세요(다른 글 없이):
            {"title": "...", "summary": "한 줄 요약", "description": "...", "beforeCode": "...", "referenceSolution": "...", "rubric": "..."}
            """;

        var challenge = ParseJson<Challenge>(await AskAsync(PersonaFor(pack, pack.CodeLanguage), [new ChatMessage(ChatRole.User, prompt)], ct));
        if (string.IsNullOrWhiteSpace(challenge.Title) || string.IsNullOrWhiteSpace(challenge.BeforeCode)
            || string.IsNullOrWhiteSpace(challenge.ReferenceSolution))
            throw new AiAnswerFormatException(Loc.T("ai.error.missingFields"));

        challenge.Id = $"{pack.IdPrefix}-{DateTime.Now:yyyyMMdd-HHmmss-fff}";
        challenge.Mode = pack.Mode;
        challenge.CodeLanguage = pack.CodeLanguage;
        challenge.Theme = technique.DisplayName;
        challenge.Difficulty = difficulty;
        return challenge;
    }

    public async Task<AiGrade> GradeAsync(Challenge challenge, string submission, CancellationToken ct = default)
    {
        var pack = PackFor(challenge);
        var details = TechniqueDetails(pack, challenge.Theme);
        var basis = pack.IsBuiltIn
            ? "해당하는 「리팩터링 2판」 기법 이름과 그 기법의 절차·동기를 근거로"
            : $"출제 팩 「{pack.Name}」의 해당 항목 이름과 그 설명·팩 지침을 근거로";
        var detailsSection = string.IsNullOrWhiteSpace(details) ? "" : $"\n## 출제 항목 설명 ({challenge.Theme})\n{details}\n";
        var codeLanguage = CodeLanguages.Normalize(challenge.CodeLanguage);
        var prompt =
            $$"""
            유저가 아래 문제를 리팩터링해 제출했습니다. 채점하고 해설하세요.

            # 문제 ({{ModeInfo.DisplayName(challenge.Mode)}} · {{challenge.Theme}} · {{challenge.Difficulty}})
            {{challenge.Description}}

            ## 채점 기준
            {{challenge.Rubric}}
            {{detailsSection}}
            ## 원본 코드
            ```{{codeLanguage}}
            {{challenge.BeforeCode}}
            ```

            ## 출제자 정답 (참고용: 다르게 풀어도 의도를 달성했고 동작이 같으면 인정)
            ```{{codeLanguage}}
            {{challenge.ReferenceSolution}}
            ```

            ## 유저 제출
            ```{{codeLanguage}}
            {{submission}}
            ```

            채점 원칙: 리팩터링은 동작을 바꾸지 않는 것이 전제입니다. 동작이 바뀌었거나 컴파일되지 않을 코드면 다른 항목을 잘했어도 40점을 넘기지 말고, 무엇이 바뀌었는지 missing 맨 앞에 씁니다. 과하게 칭찬하지 않습니다.
            explanation 은 마크다운으로, {{basis}} 왜 그렇게 고치는지 원리를 설명합니다.
            정답 코드 전체는 explanation 에 쓰지 마세요(모범답안은 따로 보여 줍니다).

            아래 JSON 객체 하나만 답하세요(다른 글 없이):
            {"score": 0~100 정수, "summary": "한 줄 총평", "good": ["잘한 점", ...], "missing": ["아쉬운 점", ...], "explanation": "..."}
            """;

        var answer = ParseJson<GradeAnswer>(await AskAsync(PersonaFor(pack, codeLanguage), [new ChatMessage(ChatRole.User, prompt)], ct));
        if (answer.Score is not { } score)
            throw new AiAnswerFormatException(Loc.T("ai.error.noScore"));
        return new AiGrade(Math.Clamp(score, 0, 100), answer.Summary ?? "", answer.Good ?? [], answer.Missing ?? [],
            answer.Explanation ?? "");
    }

    /// <summary>모범답안에 대한 대화. 수정본이 오면 RevisedCode 에 담는다.</summary>
    public async Task<SolutionRevision> ReviseSolutionAsync(Challenge challenge, IReadOnlyList<ChatMessage> conversation,
        CancellationToken ct = default)
    {
        var codeLanguage = CodeLanguages.Normalize(challenge.CodeLanguage);
        var instructions =
            $"""
            {PersonaFor(PackFor(challenge), codeLanguage)}
            지금은 유저와 함께 아래 문제의 모범답안을 검토합니다. 유저의 지적이 맞으면 인정하고 고치고, 틀리면 이유를 들어 설명합니다.
            모범답안을 고칠 때만 설명 뒤에 고친 전체 코드를 ```{codeLanguage} solution 으로 여는 코드 블록 하나로 붙입니다.
            예시·일부 코드는 ```{codeLanguage} 로 쓰고, 고치지 않을 때는 ```{codeLanguage} solution 블록을 쓰지 않습니다.

            # 문제 ({challenge.Theme})
            {challenge.Description}

            ## 원본 코드
            ```{codeLanguage}
            {challenge.BeforeCode}
            ```

            ## 지금 모범답안
            ```{codeLanguage}
            {challenge.ReferenceSolution}
            ```
            """;

        var reply = await AskAsync(instructions, conversation, ct);
        var matches = SolutionBlock.Matches(reply);
        if (matches.Count == 0)
            return new SolutionRevision(reply.Trim(), null);

        var explanation = SolutionBlock.Replace(reply, "").Trim();
        return new SolutionRevision($"{explanation}\n\n> {Loc.T("ai.solutionApplied")}".Trim(),
            matches[^1].Groups[1].Value.TrimEnd() + "\n");
    }

    private async Task<string> AskAsync(string instructions, IEnumerable<ChatMessage> messages, CancellationToken ct)
    {
        var options = new ChatOptions
        {
            Instructions = instructions,
            ModelId = string.IsNullOrWhiteSpace(modelId) ? null : modelId,
        };
        if (!string.IsNullOrWhiteSpace(effort))
            options.AdditionalProperties = new AdditionalPropertiesDictionary { ["effort"] = effort };
        var response = await chat.GetResponseAsync(messages, options, ct);
        return response.Text;
    }

    /// <summary>답에서 가장 바깥 JSON 객체를 꺼낸다(코드 블록·앞뒤 글이 붙어 와도 됨).</summary>
    internal static T ParseJson<T>(string answer)
    {
        int start = answer.IndexOf('{'), end = answer.LastIndexOf('}');
        try
        {
            if (start >= 0 && end > start && JsonSerializer.Deserialize<T>(answer[start..(end + 1)], JsonOptions) is { } value)
                return value;
        }
        catch (JsonException)
        {
        }
        throw new AiAnswerFormatException(Loc.T("ai.error.notJson"));
    }
}
