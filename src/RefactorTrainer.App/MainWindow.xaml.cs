using System.ComponentModel;
using System.Windows;
using System.Windows.Input;
using ICSharpCode.AvalonEdit.CodeCompletion;
using RefactorTrainer.App.Editor;
using RefactorTrainer.App.ViewModels;
using RefactorTrainer.Core.Services;

namespace RefactorTrainer.App;

public partial class MainWindow : Window
{
    private readonly AppSettings _settings;
    private readonly MainViewModel _vm;
    private CompletionWindow? _completionWindow;
    private bool _syncing;

    public MainWindow(AppSettings settings)
    {
        InitializeComponent();
        _settings = settings;
        _vm = new MainViewModel(settings);
        DataContext = _vm;

        // 에디터 초기 텍스트
        OriginalView.Text = _vm.BeforeCode;
        SolutionView.Text = _vm.SolutionText;
        Editor.Text = _vm.SubmissionCode;

        Editor.Options.ConvertTabsToSpaces = true;
        Editor.Options.IndentationSize = 4;

        _vm.PropertyChanged += OnVmPropertyChanged;
        Editor.TextChanged += OnEditorTextChanged;
        Editor.TextArea.TextEntered += OnTextEntered;
        Editor.TextArea.TextEntering += OnTextEntering;
        Editor.PreviewKeyDown += OnEditorPreviewKeyDown;
    }

    // ── 에디터 ↔ 뷰모델 동기화 ───────────────────────────────────

    private void OnEditorTextChanged(object? sender, EventArgs e)
    {
        if (_syncing) return;
        _syncing = true;
        _vm.SubmissionCode = Editor.Text;
        _syncing = false;
    }

    private void OnVmPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        switch (e.PropertyName)
        {
            case nameof(MainViewModel.SubmissionCode):
                if (!_syncing && Editor.Text != _vm.SubmissionCode)
                {
                    _syncing = true;
                    Editor.Text = _vm.SubmissionCode;
                    _syncing = false;
                }
                break;
            case nameof(MainViewModel.BeforeCode):
                OriginalView.Text = _vm.BeforeCode;
                break;
            case nameof(MainViewModel.SolutionText):
                SolutionView.Text = _vm.SolutionText;
                break;
        }
    }

    // ── 자동완성 ─────────────────────────────────────────────────

    private void OnEditorPreviewKeyDown(object sender, KeyEventArgs e)
    {
        // Ctrl+Space: 자동완성 열기
        if (e.Key == Key.Space && (Keyboard.Modifiers & ModifierKeys.Control) == ModifierKeys.Control)
        {
            ShowCompletion(explicitTrigger: true);
            e.Handled = true;
        }
    }

    private void OnTextEntered(object sender, TextCompositionEventArgs e)
    {
        // 글자를 입력하면 자동완성 시작
        if (e.Text.Length == 1 && (char.IsLetter(e.Text[0]) || e.Text[0] == '_'))
            ShowCompletion(explicitTrigger: false);
    }

    private void OnTextEntering(object sender, TextCompositionEventArgs e)
    {
        // 식별자가 아닌 문자를 입력하면 현재 선택 항목을 확정 삽입
        if (e.Text.Length > 0 && _completionWindow != null)
        {
            char c = e.Text[0];
            if (!char.IsLetterOrDigit(c) && c != '_')
                _completionWindow.CompletionList.RequestInsertion(e);
        }
    }

    private void ShowCompletion(bool explicitTrigger)
    {
        if (_completionWindow != null) return;

        int caret = Editor.CaretOffset;
        int wordStart = caret;
        var doc = Editor.Document;
        while (wordStart > 0 && IsIdentifierChar(doc.GetCharAt(wordStart - 1)))
            wordStart--;

        string prefix = doc.GetText(wordStart, caret - wordStart);
        if (!explicitTrigger && prefix.Length == 0) return;

        var candidates = CompletionCatalog.Build(Editor.Text, OriginalView.Text);

        var matches = candidates
            .Where(c => prefix.Length == 0 ||
                        c.Text.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
            .OrderByDescending(c => c.Priority)
            .ThenBy(c => c.Text, StringComparer.OrdinalIgnoreCase)
            .ToList();

        if (matches.Count == 0) return;

        _completionWindow = new CompletionWindow(Editor.TextArea) { StartOffset = wordStart };
        foreach (var m in matches)
            _completionWindow.CompletionList.CompletionData.Add(m);

        _completionWindow.Closed += (_, _) => _completionWindow = null;
        _completionWindow.Show();
    }

    private static bool IsIdentifierChar(char c) => char.IsLetterOrDigit(c) || c == '_';

    // ── 설정 ─────────────────────────────────────────────────────

    private void OnSettingsClick(object sender, RoutedEventArgs e)
    {
        var dialog = new SettingsWindow(_settings) { Owner = this };
        if (dialog.ShowDialog() == true)
        {
            _settings.Save();
            _vm.OnSettingsChanged();
        }
    }
}
