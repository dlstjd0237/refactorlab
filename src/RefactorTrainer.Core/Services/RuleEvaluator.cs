using System.Text.RegularExpressions;
using RefactorTrainer.Core.Models;

namespace RefactorTrainer.Core.Services;

/// <summary>
/// 정규식 룰 기반 오프라인 채점기. 인터넷/API 키 없이 동작한다.
/// </summary>
public sealed class RuleEvaluator
{
    private static readonly TimeSpan RegexTimeout = TimeSpan.FromSeconds(1);

    public EvaluationResult Evaluate(Challenge challenge, string submission)
    {
        submission ??= "";

        var passed = new List<RuleOutcome>();
        var missed = new List<RuleOutcome>();
        var warnings = new List<string>();

        // 주석은 매칭 대상에서 제외(주석에 적은 안티패턴 토큰이 오탐을 일으키지 않도록).
        string matchTarget = CodeSanitizer.RemoveComments(submission);

        int earned = 0, total = 0;

        foreach (var rule in challenge.Rules)
        {
            total += rule.Weight;
            bool ok = EvaluateRule(rule, matchTarget);

            var outcome = new RuleOutcome
            {
                Rule = rule,
                Passed = ok,
                Weight = rule.Weight,
                Message = ok ? rule.GoodFeedback : rule.MissFeedback
            };

            if (ok)
            {
                earned += rule.Weight;
                passed.Add(outcome);
            }
            else
            {
                missed.Add(outcome);
            }
        }

        if (string.IsNullOrWhiteSpace(submission))
            warnings.Add("빈 코드가 제출되었습니다.");
        else if (Normalize(submission) == Normalize(challenge.BeforeCode))
            warnings.Add("제출 코드가 원본과 동일합니다. 아직 리팩토링이 적용되지 않았습니다.");

        int score = total == 0 ? 0 : (int)Math.Round(100.0 * earned / total, MidpointRounding.AwayFromZero);

        string summary = total == 0
            ? "이 챌린지에는 자동 채점 룰이 없습니다. Claude 평가를 사용하세요."
            : $"{challenge.Rules.Count}개 항목 중 {passed.Count}개 통과 · {earned}/{total}점";

        return new EvaluationResult
        {
            Score = score,
            EarnedWeight = earned,
            TotalWeight = total,
            Passed = passed,
            Missed = missed,
            Warnings = warnings,
            Summary = summary
        };
    }

    private static bool EvaluateRule(DetectionRule rule, string code)
    {
        bool antiPresent = rule.AntiPatternRegexes.Any(r => IsMatch(code, r));
        bool goodPresent = rule.GoodPatternRegexes.Any(r => IsMatch(code, r));

        return rule.Kind switch
        {
            RuleKind.RemoveAntiPattern => !antiPresent,
            RuleKind.AddGoodPattern => goodPresent,
            RuleKind.Replace => goodPresent && !antiPresent,
            _ => false
        };
    }

    /// <summary>
    /// 잘못된 정규식이나 타임아웃은 "매칭되지 않음"으로 안전 처리한다(앱이 죽지 않도록).
    /// </summary>
    private static bool IsMatch(string code, string pattern)
    {
        if (string.IsNullOrEmpty(pattern)) return false;
        try
        {
            return Regex.IsMatch(code, pattern, RegexOptions.Multiline, RegexTimeout);
        }
        catch (ArgumentException)
        {
            return false; // 컴파일 불가능한 정규식
        }
        catch (RegexMatchTimeoutException)
        {
            return false;
        }
    }

    private static string Normalize(string s) =>
        Regex.Replace(s ?? "", @"\s+", " ").Trim();
}
