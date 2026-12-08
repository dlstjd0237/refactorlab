namespace RefactorTrainer.Core.Services;

/// <summary>모드 식별자 ↔ 표시 이름/설명 매핑.</summary>
public static class ModeInfo
{
    public const string Optimization = "Optimization";
    public const string Readability = "Readability";
    public const string Architecture = "Architecture";
    public const string Safety = "Safety";
    public const string DataStructure = "DataStructure";
    public const string Refactoring2 = "Refactoring2";

    public static string DisplayName(string mode) => mode switch
    {
        Optimization => "최적화 (Optimization)",
        Readability => "가독성 (Readability)",
        Architecture => "구조 / 설계 (Architecture)",
        Safety => "안전성 / 버그 (Safety)",
        DataStructure => "자료구조 / 메모리 (Data Structure)",
        Refactoring2 => "리팩터링 2판 (AI 출제)",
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
        _ => ""
    };
}
