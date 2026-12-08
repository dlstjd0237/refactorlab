using RefactorTrainer.Core.Services;

// 내장 챌린지의 룰이 일관적인지 기계적으로 검증한다.
//  - 모범 답안(ReferenceSolution) 은 100점이어야 한다(모든 룰 통과).
//  - 원본 코드(BeforeCode) 는 모범 답안보다 낮은 점수여야 한다(아직 리팩토링 전).
// 하나라도 어긋나면 비-0 종료 코드로 실패를 알린다(정규식 버그 조기 발견용).

using RefactorTrainer.Core.Localization;
using RefactorTrainer.Core.Models;

// 기본 언어는 영어지만, 아래 검증은 한국어 원문을 기준으로 한다.
Loc.SetLanguage(Loc.Korean);

var evaluator = new RuleEvaluator();
int failures = 0;

// 기본: 내장 챌린지. 인자로 *.json 경로를 주면 해당 파일 챌린지도 검증한다(문서 스키마 확인용).
List<Challenge> all = new(ChallengeRepository.LoadBuiltIn().Challenges);
foreach (var path in args)
{
    if (!File.Exists(path)) { Console.WriteLine($"(파일 없음: {path})"); continue; }
    var loaded = ChallengeRepository.LoadFile(path);
    Console.WriteLine($"외부 파일 로드: {path} → {loaded.Count}개");
    all.AddRange(loaded);
}

Console.WriteLine($"\n챌린지 {all.Count}개 검증\n");

foreach (var c in all)
{
    var refResult = evaluator.Evaluate(c, c.ReferenceSolution);
    var beforeResult = evaluator.Evaluate(c, c.BeforeCode);

    bool refOk = refResult.Score == 100;
    bool beforeOk = beforeResult.Score < refResult.Score;
    bool ok = refOk && beforeOk;

    if (!ok) failures++;

    Console.WriteLine($"[{(ok ? "PASS" : "FAIL")}] {c.Id}  ({c.Mode})");
    Console.WriteLine($"        모범답안 {refResult.Score,3}점 / 원본 {beforeResult.Score,3}점");

    if (!refOk)
    {
        Console.WriteLine("        ! 모범답안이 100점이 아님. 통과하지 못한 룰:");
        foreach (var miss in refResult.Missed)
            Console.WriteLine($"            - {miss.Rule.Id} ({miss.Rule.Title})");
    }
    if (!beforeOk)
    {
        Console.WriteLine("        ! 원본이 모범답안보다 낮지 않음. 원본에서 통과해버린 룰:");
        foreach (var pass in beforeResult.Passed)
            Console.WriteLine($"            - {pass.Rule.Id} ({pass.Rule.Title})");
    }
}

failures += await AiChecks.RunAsync();
failures += await PackChecks.RunAsync();
failures += LocChecks.Run();

Console.WriteLine();
if (failures == 0)
{
    Console.WriteLine("모든 검증 통과 ✓");
    return 0;
}

Console.WriteLine($"검증 실패 {failures}개 ✗");
return 1;
