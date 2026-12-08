using System.Text.Json;
using RefactorTrainer.Core.Models;

namespace RefactorTrainer.Core.Localization;

/// <summary>UI 언어. Code 는 설정에 저장되는 값, EnglishName 은 AI 에게 알려 줄 언어 이름.</summary>
public sealed record LanguageInfo(string Code, string NativeName, string EnglishName);

/// <summary>
/// 화면 문자열. Localization\Strings\&lt;언어&gt;\*.json(키 → 문장, 평평한 객체)을 모두 읽어 합친다.
/// 찾는 순서: 지금 언어 → 영어 → 한국어(원문) → 키 그대로.
/// 언어는 앱 시작 때 한 번 정한다(바꾸면 다시 시작).
/// </summary>
public static class Loc
{
    public const string English = "en";
    public const string Korean = "ko";
    public const string Default = English;

    public static IReadOnlyList<LanguageInfo> Languages { get; } =
    [
        new("en", "English", "English"),
        new("ko", "한국어", "Korean"),
        new("zh-CN", "简体中文", "Simplified Chinese"),
        new("ja", "日本語", "Japanese"),
    ];

    private static readonly Dictionary<string, Dictionary<string, string>> Tables = LoadTables();

    public static string Current { get; private set; } = Default;

    public static LanguageInfo CurrentInfo => Languages.First(l => l.Code == Current);

    public static string Normalize(string? code) =>
        Languages.FirstOrDefault(l => string.Equals(l.Code, code, StringComparison.OrdinalIgnoreCase))?.Code ?? Default;

    public static void SetLanguage(string? code) => Current = Normalize(code);

    /// <summary>키의 문장. 없으면 영어 → 한국어 → 키.</summary>
    public static string T(string key) =>
        Find(Current, key) ?? Find(English, key) ?? Find(Korean, key) ?? key;

    /// <summary>{0} 자리표시자가 있는 문장.</summary>
    public static string T(string key, params object?[] args) => string.Format(T(key), args);

    /// <summary>지금 언어에만 있는지(내장 문제 덮어쓰기처럼 없으면 원문을 써야 할 때).</summary>
    public static string? TryCurrent(string key) => Find(Current, key);

    /// <summary>특정 언어 표의 키 목록(검증용).</summary>
    public static IReadOnlyCollection<string> Keys(string code) =>
        Tables.TryGetValue(code, out var table) ? table.Keys : [];

    private static string? Find(string code, string key) =>
        Tables.TryGetValue(code, out var table) && table.TryGetValue(key, out var text) ? text : null;

    /// <summary>
    /// 내장 문제를 지금 언어로 바꾼 복사본. 키: challenge.&lt;Id&gt;.title|summary|description|theme|rubric,
    /// challenge.&lt;Id&gt;.rule.&lt;RuleId&gt;.title|good|miss|principle. 번역이 없는 칸은 원문(한국어) 그대로.
    /// </summary>
    public static Challenge LocalizeBuiltIn(Challenge source)
    {
        if (Current == Korean) return source;
        string Pick(string field, string original) => TryCurrent($"challenge.{source.Id}.{field}") ?? original;

        return new Challenge
        {
            Id = source.Id,
            Mode = source.Mode,
            Difficulty = source.Difficulty,
            BeforeCode = source.BeforeCode,
            ReferenceSolution = source.ReferenceSolution,
            Theme = Pick("theme", source.Theme),
            Title = Pick("title", source.Title),
            Summary = Pick("summary", source.Summary),
            Description = Pick("description", source.Description),
            Rubric = Pick("rubric", source.Rubric),
            Rules = source.Rules.Select(r => new DetectionRule
            {
                Id = r.Id,
                Kind = r.Kind,
                Weight = r.Weight,
                AntiPatternRegexes = r.AntiPatternRegexes,
                GoodPatternRegexes = r.GoodPatternRegexes,
                Title = Pick($"rule.{r.Id}.title", r.Title),
                GoodFeedback = Pick($"rule.{r.Id}.good", r.GoodFeedback),
                MissFeedback = Pick($"rule.{r.Id}.miss", r.MissFeedback),
                Principle = Pick($"rule.{r.Id}.principle", r.Principle),
            }).ToList(),
        };
    }

    private static Dictionary<string, Dictionary<string, string>> LoadTables()
    {
        var tables = new Dictionary<string, Dictionary<string, string>>(StringComparer.OrdinalIgnoreCase);
        var assembly = typeof(Loc).Assembly;
        foreach (var name in assembly.GetManifestResourceNames())
        {
            // i18n/<언어>\<파일>.json (RecursiveDir 구분자는 \ 또는 /)
            if (!name.StartsWith("i18n/", StringComparison.Ordinal) || !name.EndsWith(".json", StringComparison.Ordinal))
                continue;
            var parts = name["i18n/".Length..].Split('/', '\\');
            if (parts.Length < 2) continue;

            using var stream = assembly.GetManifestResourceStream(name)!;
            var map = JsonSerializer.Deserialize<Dictionary<string, string>>(stream,
                new JsonSerializerOptions { ReadCommentHandling = JsonCommentHandling.Skip, AllowTrailingCommas = true }) ?? new();
            if (!tables.TryGetValue(parts[0], out var table))
                tables[parts[0]] = table = new Dictionary<string, string>(StringComparer.Ordinal);
            foreach (var (key, text) in map)
                table[key] = text;
        }
        return tables;
    }
}
