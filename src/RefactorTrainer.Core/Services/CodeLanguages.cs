namespace RefactorTrainer.Core.Services;

/// <summary>문제 코드의 언어. id 는 코드 블록 표시(```cpp)와 편집기 색 규칙을 고르는 데 쓴다.</summary>
public static class CodeLanguages
{
    public const string CSharp = "csharp";

    private static readonly (string Id, string Name, string[] Aliases)[] Known =
    [
        (CSharp, "C#", ["c#", "cs"]),
        ("cpp", "C++", ["c++", "cxx", "cc"]),
        ("c", "C", []),
        ("java", "Java", []),
        ("kotlin", "Kotlin", ["kt"]),
        ("javascript", "JavaScript", ["js"]),
        ("typescript", "TypeScript", ["ts"]),
        ("python", "Python", ["py"]),
        ("lua", "Lua", []),
        ("go", "Go", ["golang"]),
        ("rust", "Rust", ["rs"]),
        ("swift", "Swift", []),
        ("gdscript", "GDScript", []),
    ];

    /// <summary>"C++"·"cpp" 처럼 적어도 같은 id 로. 비우면 C#, 목록에 없는 언어는 적은 그대로(소문자, 띄어쓰기는 -: 코드 블록 표시 한 단어로) 쓴다.</summary>
    public static string Normalize(string? raw)
    {
        var value = raw?.Trim().ToLowerInvariant() ?? "";
        if (value.Length == 0) return CSharp;
        foreach (var (id, _, aliases) in Known)
            if (value == id || aliases.Contains(value)) return id;
        return string.Join('-', value.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));
    }

    /// <summary>AI 지시문에 넣을 이름(C++, Python 등).</summary>
    public static string Name(string? id)
    {
        var normalized = Normalize(id);
        return Known.FirstOrDefault(k => k.Id == normalized).Name ?? id!.Trim();
    }
}
