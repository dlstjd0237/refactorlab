namespace RefactorTrainer.Core.Services;

/// <summary>모드 식별자 ↔ 표시 이름/설명 매핑. 출제 팩 모드는 "pack:&lt;id&gt;".</summary>
public static class ModeInfo
{
    public const string Optimization = "Optimization";
    public const string Readability = "Readability";
    public const string Architecture = "Architecture";
    public const string Safety = "Safety";
    public const string DataStructure = "DataStructure";
    public const string Refactoring2 = "Refactoring2";
    public const string PackPrefix = "pack:";

    private static IReadOnlyList<TrainingPack> _packs = [TrainingPacks.Refactoring2];

    /// <summary>지금 읽어 둔 출제 팩(내장 포함). <see cref="TrainingPacks.Load"/> 가 갱신한다.</summary>
    public static IReadOnlyList<TrainingPack> Packs => _packs;

    public static void SetPacks(IReadOnlyList<TrainingPack> packs) => _packs = packs;

    /// <summary>모드에 해당하는 팩(내장 모드 문제는 null).</summary>
    public static TrainingPack? FindPack(string mode) => _packs.FirstOrDefault(p => p.Mode == mode);

    public static bool IsPackMode(string mode) => mode.StartsWith(PackPrefix, StringComparison.Ordinal);

    /// <summary>문제가 없어도 목록에 보일 사용자 팩 모드.</summary>
    public static IEnumerable<string> PackModes => _packs.Where(p => !p.IsBuiltIn).Select(p => p.Mode);

    public static string DisplayName(string mode) => mode switch
    {
        Optimization => "최적화 (Optimization)",
        Readability => "가독성 (Readability)",
        Architecture => "구조 / 설계 (Architecture)",
        Safety => "안전성 / 버그 (Safety)",
        DataStructure => "자료구조 / 메모리 (Data Structure)",
        Refactoring2 => "리팩터링 2판 (AI 출제)",
        _ when IsPackMode(mode) => FindPack(mode) is { } pack
            ? $"{pack.Name} (AI 출제)"
            : $"{mode[PackPrefix.Length..]} (팩 없음)",
        _ => mode
    };

    public static string Describe(string mode) => mode switch
    {
        Optimization => "GC 할당, 캐싱, 자료구조 선택 등 런타임 성능을 끌어올리는 리팩토링.",
        Readability => "네이밍, 가드 클로즈, 메서드 분해 등 사람이 읽기 좋은 코드로 만드는 리팩토링.",
        Architecture => "책임 분리, 결합도 낮추기, 다형성 등 유지보수성을 높이는 구조 리팩토링.",
        Safety => "null 검사, 경계 조건, 부동소수점 비교 등 런타임 버그·크래시를 예방하는 리팩토링.",
        DataStructure => "자료구조 선택과 박싱 제거 등으로 시간복잡도와 메모리를 개선하는 리팩토링.",
        Refactoring2 => "마틴 파울러 「리팩터링 2판」 기법으로 AI 가 만든 문제. AI 가 채점·해설합니다.",
        _ when IsPackMode(mode) => FindPack(mode) is { } pack
            ? (string.IsNullOrWhiteSpace(pack.Description) ? $"출제 팩 「{pack.Name}」으로 AI 가 만든 문제." : pack.Description)
              + " AI 가 채점·해설합니다."
            : "이 문제를 만든 출제 팩이 packs 폴더에 없습니다. 문제는 그대로 풀 수 있습니다.",
        _ => ""
    };
}
