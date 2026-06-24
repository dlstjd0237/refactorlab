using System.Windows.Media;
using ICSharpCode.AvalonEdit.CodeCompletion;
using ICSharpCode.AvalonEdit.Document;
using ICSharpCode.AvalonEdit.Editing;

namespace RefactorTrainer.App.Editor;

/// <summary>자동완성 목록 항목 한 개.</summary>
public sealed class CompletionData : ICompletionData
{
    public CompletionData(string text, string kind, string description, double priority)
    {
        Text = text;
        _kind = kind;
        _description = description;
        Priority = priority;
    }

    private readonly string _kind;
    private readonly string _description;

    public ImageSource? Image => null;

    public string Text { get; }

    // 목록에 표시되는 내용: "이름   종류"
    public object Content => Text;

    public object Description =>
        string.IsNullOrEmpty(_description) ? _kind : $"{_kind} · {_description}";

    public double Priority { get; }

    public void Complete(TextArea textArea, ISegment completionSegment, EventArgs insertionRequestEventArgs)
        => textArea.Document.Replace(completionSegment, Text);
}
