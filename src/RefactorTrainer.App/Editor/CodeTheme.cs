using System.Windows;
using System.Windows.Media;
using System.Xml;
using ICSharpCode.AvalonEdit;
using ICSharpCode.AvalonEdit.Highlighting;
using ICSharpCode.AvalonEdit.Highlighting.Xshd;

namespace RefactorTrainer.App.Editor;

/// <summary>코드 편집기 색. AvalonEdit 내장 C# 강조 규칙에 VS Code Dark+/Light+ 색을 입힌다.</summary>
internal static class CodeTheme
{
    private static readonly Dictionary<bool, IHighlightingDefinition> Definitions = new();

    // 이름 → (다크, 라이트). 목록에 없는 키워드 종류는 Keyword 색.
    private static readonly Dictionary<string, (string Dark, string Light)> Palette = new()
    {
        ["Comment"] = ("#6A9955", "#008000"),
        ["String"] = ("#CE9178", "#A31515"),
        ["Char"] = ("#CE9178", "#A31515"),
        ["StringInterpolation"] = ("#D4D4D4", "#1F1F1F"),
        ["Preprocessor"] = ("#9B9B9B", "#808080"),
        ["MethodCall"] = ("#DCDCAA", "#795E26"),
        ["NumberLiteral"] = ("#B5CEA8", "#098658"),
        ["Keywords"] = ("#C586C0", "#AF00DB"),
        ["GotoKeywords"] = ("#C586C0", "#AF00DB"),
        ["ExceptionKeywords"] = ("#C586C0", "#AF00DB"),
    };
    private static readonly (string Dark, string Light) Keyword = ("#569CD6", "#0000FF");

    public static void Apply(bool dark, params TextEditor[] editors)
    {
        var definition = Get(dark);
        // 해설 마크다운 안 코드 블록(MdXaml)도 같은 색으로 그리게 등록한다.
        HighlightingManager.Instance.RegisterHighlighting("C#", [".cs", ".csharp", ".c#"], definition);
        var text = Brush(dark ? "#D4D4D4" : "#1F1F1F");
        var lineNumbers = Brush(dark ? "#6E7681" : "#9AA0A6");
        foreach (var editor in editors)
        {
            editor.SyntaxHighlighting = definition;
            editor.Foreground = text;
            editor.LineNumbersForeground = lineNumbers;
            editor.TextArea.Caret.CaretBrush = text;
        }
    }

    private static IHighlightingDefinition Get(bool dark)
    {
        if (Definitions.TryGetValue(dark, out var cached)) return cached;

        using var stream = typeof(HighlightingManager).Assembly
            .GetManifestResourceStream("ICSharpCode.AvalonEdit.Highlighting.Resources.CSharp-Mode.xshd")!;
        using var reader = XmlReader.Create(stream);
        var xshd = HighlightingLoader.LoadXshd(reader);
        foreach (var color in xshd.Elements.OfType<XshdColor>())
        {
            if (color.Name == "Punctuation") continue;
            var (darkColor, lightColor) = Palette.GetValueOrDefault(color.Name, Keyword);
            color.Foreground = new SimpleHighlightingBrush((Color)ColorConverter.ConvertFromString(dark ? darkColor : lightColor));
            color.FontWeight = FontWeights.Normal;
        }
        return Definitions[dark] = HighlightingLoader.Load(xshd, HighlightingManager.Instance);
    }

    private static SolidColorBrush Brush(string hex)
    {
        var brush = new SolidColorBrush((Color)ColorConverter.ConvertFromString(hex));
        brush.Freeze();
        return brush;
    }
}
