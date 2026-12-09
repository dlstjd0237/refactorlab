namespace RefactorTrainer.Core.Models;

/// <summary>
/// 리팩토링 챌린지 한 개. 모드(최적화/가독성/구조)별로 분류된다.
/// </summary>
public sealed class Challenge
{
    public string Id { get; set; } = "";

    /// <summary>"Optimization" | "Readability" | "Architecture"</summary>
    public string Mode { get; set; } = "";

    public string Theme { get; set; } = "";
    public string Title { get; set; } = "";

    /// <summary>"Easy" | "Medium" | "Hard"</summary>
    public string Difficulty { get; set; } = "";

    public string Summary { get; set; } = "";

    /// <summary>상황·문제·리팩토링 목표를 설명하는 본문(마크다운/평문).</summary>
    public string Description { get; set; } = "";

    /// <summary>코드 언어 id(<see cref="Services.CodeLanguages"/>). 예전 문제·내장 문제는 C#.</summary>
    public string CodeLanguage { get; set; } = Services.CodeLanguages.CSharp;

    /// <summary>유저가 리팩토링할 원본 코드.</summary>
    public string BeforeCode { get; set; } = "";

    /// <summary>모범 답안(평가/해설 기준, 정답 공개 버튼에서 사용).</summary>
    public string ReferenceSolution { get; set; } = "";

    /// <summary>룰 기반 채점 항목.</summary>
    public List<DetectionRule> Rules { get; set; } = new();

    /// <summary>Claude API 평가에 전달할 채점 기준(자유 서술).</summary>
    public string Rubric { get; set; } = "";

    public string DisplayName => $"[{Difficulty}] {Title}";
}
