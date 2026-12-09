using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using ICSharpCode.AvalonEdit.CodeCompletion;
using RefactorTrainer.App.Editor;
using RefactorTrainer.App.ViewModels;
using RefactorTrainer.Core.Localization;
using RefactorTrainer.Core.Services;
using Wpf.Ui.Appearance;
using Wpf.Ui.Controls;

namespace RefactorTrainer.App;

public partial class MainWindow : FluentWindow
{
    private readonly AppSettings _settings;
    private readonly MainViewModel _vm;
    private CompletionWindow? _completionWindow;
    private bool _syncing;
    private bool _watchingSystemTheme;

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

        ApplicationThemeManager.Changed += (_, _) => ApplyCodeTheme();
        Loaded += (_, _) => ApplyTheme();

        _vm.ResultsShown += () => ResultScroll.ScrollToHome();
        _vm.SolutionChat.CollectionChanged += (_, e) =>
        {
            if (e.Action == System.Collections.Specialized.NotifyCollectionChangedAction.Add)
                Dispatcher.BeginInvoke(ResultScroll.ScrollToEnd, System.Windows.Threading.DispatcherPriority.Background);
        };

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
            case nameof(MainViewModel.SelectedChallenge):
                ApplyCodeTheme();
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

        var candidates = CompletionCatalog.Build(CodeLanguages.Normalize(_vm.SelectedChallenge?.CodeLanguage) == CodeLanguages.CSharp,
            Editor.Text, OriginalView.Text);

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

    /// <summary>설정의 테마(시스템·라이트·다크)를 적용한다. 시스템이면 Windows 테마 변경도 따라간다.</summary>
    private void ApplyTheme()
    {
        if (_watchingSystemTheme)
        {
            SystemThemeWatcher.UnWatch(this);
            _watchingSystemTheme = false;
        }

        switch (_settings.Theme)
        {
            case AppSettings.ThemeLight:
                ApplicationThemeManager.Apply(ApplicationTheme.Light, WindowBackdropType.Mica);
                break;
            case AppSettings.ThemeDark:
                ApplicationThemeManager.Apply(ApplicationTheme.Dark, WindowBackdropType.Mica);
                break;
            default:
                ApplicationThemeManager.ApplySystemTheme();
                SystemThemeWatcher.Watch(this, WindowBackdropType.Mica);
                _watchingSystemTheme = true;
                break;
        }
        ApplyCodeTheme();
    }

    /// <summary>테마와 지금 문제의 코드 언어에 맞춰 편집기 색을 칠한다.</summary>
    private void ApplyCodeTheme() =>
        CodeTheme.Apply(ApplicationThemeManager.GetAppTheme() == ApplicationTheme.Dark, _vm.SelectedChallenge?.CodeLanguage,
            OriginalView, Editor, SolutionView);

    private static readonly DependencyPropertyDescriptor MarkdownDocument =
        DependencyPropertyDescriptor.FromProperty(FlowDocumentScrollViewer.DocumentProperty, typeof(FlowDocumentScrollViewer));

    /// <summary>MdXaml 은 목록마다 Circle 기호를 직접 지정하는데 이 글꼴에선 'ɔ' 로 그려져서, 문서가 바뀔 때마다 • 로 바꾼다.</summary>
    private void OnMarkdownLoaded(object sender, RoutedEventArgs e)
    {
        var viewer = (FlowDocumentScrollViewer)sender;
        MarkdownDocument.RemoveValueChanged(viewer, OnMarkdownDocumentChanged);
        MarkdownDocument.AddValueChanged(viewer, OnMarkdownDocumentChanged);
        OnMarkdownDocumentChanged(viewer, EventArgs.Empty);
    }

    private static void OnMarkdownDocumentChanged(object? sender, EventArgs e)
    {
        if (sender is FlowDocumentScrollViewer { Document: { } document })
            UseDiscMarkers(document.Blocks);
    }

    private static void UseDiscMarkers(BlockCollection blocks)
    {
        foreach (var block in blocks)
        {
            if (block is List list)
            {
                if (list.MarkerStyle != TextMarkerStyle.Decimal) list.MarkerStyle = TextMarkerStyle.Disc;
                foreach (var item in list.ListItems) UseDiscMarkers(item.Blocks);
            }
            else if (block is Section section)
            {
                UseDiscMarkers(section.Blocks);
            }
        }
    }

    /// <summary>마크다운이 휠을 먹지 않게 감싼 스크롤(결과 패널·문제 설명)로 넘긴다.</summary>
    private void OnNestedMouseWheel(object sender, MouseWheelEventArgs e)
    {
        var parent = VisualTreeHelper.GetParent((DependencyObject)sender);
        while (parent is not null and not ScrollViewer) parent = VisualTreeHelper.GetParent(parent);
        if (parent is not ScrollViewer outer) return;
        e.Handled = true;
        outer.ScrollToVerticalOffset(outer.VerticalOffset - e.Delta);
    }

    // ── 설정 ─────────────────────────────────────────────────────

    private void OnDeleteSavedClick(object sender, RoutedEventArgs e)
    {
        var answer = System.Windows.MessageBox.Show(this, Loc.T("main.deleteSaved.confirm", _vm.SavedFileAction), "RefactorTrainer",
            System.Windows.MessageBoxButton.OKCancel, System.Windows.MessageBoxImage.Question);
        if (answer == System.Windows.MessageBoxResult.OK) _vm.DeleteSavedFile();
    }

    private void OnSettingsClick(object sender, RoutedEventArgs e)
    {
        var languageBefore = _settings.Language;
        var dialog = new SettingsWindow(_settings) { Owner = this };
        if (dialog.ShowDialog() == true)
        {
            _settings.Save();
            ApplyTheme();
            _vm.OnSettingsChanged();
            if (_settings.Language != languageBefore) AskRestartForLanguage(languageBefore);
        }
        else
        {
            _vm.ReloadPacksCommand.Execute(null); // 취소해도 그사이 만든 예시 팩은 보이게
        }
    }

    /// <summary>언어는 시작할 때 정해지므로, 바꾸면 다시 시작한다(새 언어로 묻는다).</summary>
    private void AskRestartForLanguage(string languageBefore)
    {
        Loc.SetLanguage(_settings.Language);
        var answer = System.Windows.MessageBox.Show(this, Loc.T("settings.language.restart"), "RefactorTrainer",
            System.Windows.MessageBoxButton.OKCancel, System.Windows.MessageBoxImage.Question);
        if (answer != System.Windows.MessageBoxResult.OK)
        {
            Loc.SetLanguage(languageBefore); // 이번 실행은 원래 언어 그대로(새 언어는 다음 실행부터)
            return;
        }

        if (Environment.ProcessPath is { } exe)
        {
            var start = new System.Diagnostics.ProcessStartInfo(exe) { UseShellExecute = false };
            if (System.IO.Path.GetFileNameWithoutExtension(exe).Equals("dotnet", StringComparison.OrdinalIgnoreCase))
                start.ArgumentList.Add(System.Reflection.Assembly.GetEntryAssembly()!.Location); // dotnet App.dll 로 띄운 경우
            System.Diagnostics.Process.Start(start);
        }
        System.Windows.Application.Current.Shutdown();
    }
}
