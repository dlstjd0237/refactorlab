using RefactorTrainer.Core.Localization;

namespace RefactorTrainer.Core.Models;

/// <summary>룰 하나에 대한 채점 결과.</summary>
public sealed class RuleOutcome
{
    public DetectionRule Rule { get; init; } = default!;
    public bool Passed { get; init; }
    public int Weight { get; init; }

    /// <summary>통과 시 GoodFeedback, 실패 시 MissFeedback.</summary>
    public string Message { get; init; } = "";

    public string Title => Rule.Title;
    public string Principle => Rule.Principle;
}

/// <summary>룰 기반 평가 전체 결과.</summary>
public sealed class EvaluationResult
{
    public int Score { get; init; }          // 0..100
    public int EarnedWeight { get; init; }
    public int TotalWeight { get; init; }

    public List<RuleOutcome> Passed { get; init; } = new();
    public List<RuleOutcome> Missed { get; init; } = new();

    /// <summary>코드 미변경, 빈 제출 등 휴리스틱 경고.</summary>
    public List<string> Warnings { get; init; } = new();

    public string Summary { get; init; } = "";

    public string Grade => GradeFor(Score);

    public static string GradeFor(int score) => score switch
    {
        >= 90 => Loc.T("grade.excellent"),
        >= 75 => Loc.T("grade.good"),
        >= 50 => Loc.T("grade.fair"),
        >= 25 => Loc.T("grade.poor"),
        _ => Loc.T("grade.needsWork")
    };
}
