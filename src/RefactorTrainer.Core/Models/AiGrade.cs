namespace RefactorTrainer.Core.Models;

/// <summary>AI 채점 결과. Explanation 은 마크다운 해설.</summary>
public sealed record AiGrade(int Score, string Summary, List<string> Good, List<string> Missing, string Explanation)
{
    public string Grade => EvaluationResult.GradeFor(Score);
}
