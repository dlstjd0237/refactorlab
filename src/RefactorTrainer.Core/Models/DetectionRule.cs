namespace RefactorTrainer.Core.Models;

/// <summary>
/// 한 룰이 코드에서 "무엇"을 감지하는지에 대한 의미.
/// </summary>
public enum RuleKind
{
    /// <summary>안티패턴이 제출 코드에서 사라졌으면 통과.</summary>
    RemoveAntiPattern,

    /// <summary>권장 패턴이 제출 코드에 추가됐으면 통과.</summary>
    AddGoodPattern,

    /// <summary>권장 패턴이 있고 동시에 안티패턴이 없어야 통과.</summary>
    Replace
}

/// <summary>
/// 룰 기반(오프라인) 채점에 쓰이는 단일 평가 항목.
/// 정규식으로 제출 코드를 검사해 통과/실패를 가린다.
/// </summary>
public sealed class DetectionRule
{
    public string Id { get; set; } = "";
    public string Title { get; set; } = "";
    public RuleKind Kind { get; set; } = RuleKind.AddGoodPattern;

    /// <summary>이 항목의 배점(가중치).</summary>
    public int Weight { get; set; } = 10;

    /// <summary>안티패턴(나쁜 코드)을 식별하는 정규식들. 하나라도 매칭되면 "존재"로 본다.</summary>
    public List<string> AntiPatternRegexes { get; set; } = new();

    /// <summary>권장 패턴(좋은 코드)을 식별하는 정규식들. 하나라도 매칭되면 "존재"로 본다.</summary>
    public List<string> GoodPatternRegexes { get; set; } = new();

    /// <summary>통과했을 때 보여줄 피드백(✅).</summary>
    public string GoodFeedback { get; set; } = "";

    /// <summary>실패했을 때 보여줄 피드백(⚠️).</summary>
    public string MissFeedback { get; set; } = "";

    /// <summary>"왜 이게 더 좋은가" — 동작 원리 설명(💡).</summary>
    public string Principle { get; set; } = "";
}
