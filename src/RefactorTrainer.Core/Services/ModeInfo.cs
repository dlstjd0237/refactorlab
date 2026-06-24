namespace RefactorTrainer.Core.Services;

/// <summary>모드 식별자 ↔ 표시 이름/설명 매핑.</summary>
public static class ModeInfo
{
    public const string Optimization = "Optimization";
    public const string Readability = "Readability";
    public const string Architecture = "Architecture";

    public static string DisplayName(string mode) => mode switch
    {
        Optimization => "최적화 (Optimization)",
        Readability => "가독성 (Readability)",
        Architecture => "구조 / 설계 (Architecture)",
        _ => mode
    };

    public static string Describe(string mode) => mode switch
    {
        Optimization => "GC 할당, 캐싱, 자료구조 선택 등 런타임 성능을 끌어올리는 리팩토링.",
        Readability => "네이밍, 가드 클로즈, 메서드 분해 등 사람이 읽기 좋은 코드로 만드는 리팩토링.",
        Architecture => "책임 분리, 결합도 낮추기, 다형성 등 유지보수성을 높이는 구조 리팩토링.",
        _ => ""
    };
}
