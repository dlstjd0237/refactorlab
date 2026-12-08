using System.Text.Json;
using RefactorTrainer.Core.Localization;
using RefactorTrainer.Core.Models;
using RefactorTrainer.Core.Services;

// 코어 문자열표(core.json·catalog.json)가 언어마다 빠짐없는지, 언어를 바꾸면 화면 문자열이 바뀌는지 검증한다.
internal static class LocChecks
{
    private static int _failures;

    private static void Check(bool ok, string name)
    {
        Console.WriteLine($"[{(ok ? "PASS" : "FAIL")}] {name}");
        if (!ok) _failures++;
    }

    /// <summary>Core 어셈블리에 넣은 i18n/&lt;언어&gt;/&lt;파일&gt; 한 개(없으면 null).</summary>
    private static Dictionary<string, string>? Table(string language, string file)
    {
        var assembly = typeof(Loc).Assembly;
        var name = assembly.GetManifestResourceNames().FirstOrDefault(n =>
            n.StartsWith("i18n/", StringComparison.Ordinal)
            && n["i18n/".Length..].Split('/', '\\') is [var lang, var f] && lang == language && f == file);
        if (name is null) return null;
        using var stream = assembly.GetManifestResourceStream(name)!;
        return JsonSerializer.Deserialize<Dictionary<string, string>>(stream,
            new JsonSerializerOptions { ReadCommentHandling = JsonCommentHandling.Skip, AllowTrailingCommas = true });
    }

    public static int Run()
    {
        Console.WriteLine("\n다국어 문자열 검증\n");
        var previous = Loc.Current;
        try
        {
            // core.json: 네 언어 모두 같은 키, 빈 값 없음.
            var tables = Loc.Languages.ToDictionary(l => l.Code, l => Table(l.Code, "core.json"));
            var allKeys = tables.Values.Where(t => t is not null).SelectMany(t => t!.Keys).ToHashSet();
            foreach (var (code, table) in tables)
            {
                var missing = table is null ? allKeys.ToList() : allKeys.Where(k => !table.ContainsKey(k)).ToList();
                var empty = table?.Where(p => string.IsNullOrWhiteSpace(p.Value)).Select(p => p.Key).ToList() ?? [];
                Check(table is not null && missing.Count == 0 && empty.Count == 0,
                    $"core.json [{code}]: 키 {allKeys.Count}개 모두 있음"
                    + (missing.Count + empty.Count > 0 ? $" — 빠짐/빈 값: {string.Join(", ", missing.Concat(empty))}" : ""));
            }

            // catalog.json: 중국어·일본어는 66개 기법 이름을 모두 번역.
            var techniques = RefactoringCatalog.All.Select(t => t.EnglishName).Distinct().ToList();
            Check(techniques.Count == 66, "카탈로그: 기법 66개");
            foreach (var code in new[] { "zh-CN", "ja" })
            {
                var table = Table(code, "catalog.json");
                var missing = techniques.Where(t => table is null || !table.TryGetValue("technique." + t, out var v) || string.IsNullOrWhiteSpace(v)).ToList();
                Check(table is not null && missing.Count == 0,
                    $"catalog.json [{code}]: 기법 이름 66개" + (missing.Count > 0 ? $" — 빠짐: {string.Join(", ", missing)}" : ""));
            }

            Loc.SetLanguage("zh-CN");
            Check(RefactoringCatalog.All[0].LocalizedName == "提炼函数", "카탈로그: 중국어 기법 이름");
            Loc.SetLanguage("ja");
            Check(RefactoringCatalog.All[0].LocalizedName == "関数の抽出", "카탈로그: 일본어 기법 이름");

            // 영어: 모드 이름·등급·채점 요약이 영어로.
            Loc.SetLanguage("en");
            Check(ModeInfo.DisplayName(ModeInfo.Optimization) == "Optimization"
                  && ModeInfo.DisplayName("pack:gone") == "gone (pack missing)"
                  && ModeInfo.DisplayName(ModeInfo.Refactoring2) == "Refactoring, 2nd Ed. (AI)"
                  && ModeInfo.Describe(ModeInfo.Readability).StartsWith("Refactorings that"), "영어: 모드 이름·설명");
            Check(EvaluationResult.GradeFor(95) == "Excellent" && EvaluationResult.GradeFor(0) == "Needs work", "영어: 등급 이름");
            var challenge = BuiltInChallenges.All[0];
            var result = new RuleEvaluator().Evaluate(challenge, challenge.BeforeCode);
            Check(result.Summary.Contains("checks passed") && result.Warnings.Any(w => w.Contains("identical")), "영어: 룰 채점 요약·경고");
            Check(TrainingPacks.Refactoring2.Name == "Refactoring, 2nd Ed.", "영어: 내장 팩 이름");

            // 예시 팩: 지금 언어로 쓰고, 어느 언어든 같은 구조(id solid, 항목 5개, 지침).
            var folder = Path.Combine(Path.GetTempPath(), "refactortrainer-loc-" + Guid.NewGuid().ToString("N"));
            try
            {
                var file = TrainingPacks.CreateSample(folder);
                var pack = TrainingPacks.Parse(File.ReadAllText(file), "solid");
                Check(File.ReadAllText(file) == TrainingPacks.SampleMarkdownEnglish && pack.Name == "SOLID Principles"
                      && Path.GetFileName(Path.GetDirectoryName(file)) == "solid", "영어: 예시 팩을 영어로 만듦");
            }
            finally
            {
                Directory.Delete(folder, recursive: true);
            }
            foreach (var language in Loc.Languages)
            {
                var sample = TrainingPacks.Parse(TrainingPacks.SampleFor(language.Code), "solid");
                Check(sample.Id == "solid" && sample.Techniques.Count == 5 && sample.Description.Length > 0
                      && sample.Guidelines.Contains("MonoBehaviour") && sample.Techniques.All(t => t.Details.Contains('\n'))
                      && sample.Techniques[0].KoreanName.Contains("(SRP)"), $"예시 팩 [{language.Code}]: 구조가 같음");
            }
            Check(TrainingPacks.SampleFor("ko") == TrainingPacks.SampleMarkdown, "예시 팩: 한국어는 원문 그대로");
        }
        finally
        {
            // 내장 문제: 영어·중국어·일본어로 바꾸면 화면에 보이는 칸에 한글이 남지 않음(코드는 그대로).
            foreach (var lang in new[] { "en", "zh-CN", "ja" })
            {
                Loc.SetLanguage(lang);
                var leftovers = BuiltInChallenges.All
                    .SelectMany(c => new[] { c.Title, c.Summary, c.Description, c.Theme, c.Rubric }
                        .Concat(c.Rules.SelectMany(r => new[] { r.Title, r.GoodFeedback, r.MissFeedback, r.Principle })))
                    .Count(text => text.Any(ch => ch is >= '가' and <= '힣'));
                Check(leftovers == 0 && BuiltInChallenges.All.Count == BuiltInChallenges.Source.Count
                      && BuiltInChallenges.All.Zip(BuiltInChallenges.Source).All(p => p.First.BeforeCode == p.Second.BeforeCode && p.First.Rules.Count == p.Second.Rules.Count),
                    $"내장 문제 번역({lang}): 한글 남은 칸 {leftovers}개, 코드·규칙은 원문 그대로");
            }

            Loc.SetLanguage(previous);
        }
        return _failures;
    }
}
