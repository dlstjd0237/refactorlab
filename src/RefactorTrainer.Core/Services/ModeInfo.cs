using RefactorTrainer.Core.Localization;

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
        Optimization or Readability or Architecture or Safety or DataStructure or Refactoring2 => Loc.T($"mode.{mode}.name"),
        _ when IsPackMode(mode) => FindPack(mode) is { } pack
            ? Loc.T("mode.pack.name", pack.Name)
            : Loc.T("mode.pack.missing.name", mode[PackPrefix.Length..]),
        _ => mode
    };

    public static string Describe(string mode) => mode switch
    {
        Optimization or Readability or Architecture or Safety or DataStructure or Refactoring2 => Loc.T($"mode.{mode}.description"),
        _ when IsPackMode(mode) => FindPack(mode) is { } pack
            ? (string.IsNullOrWhiteSpace(pack.Description) ? Loc.T("mode.pack.description.default", pack.Name) : pack.Description)
              + " " + Loc.T("mode.pack.description.aiGrades")
            : Loc.T("mode.pack.missing.description"),
        _ => ""
    };
}
