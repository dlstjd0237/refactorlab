using System.Collections.ObjectModel;
using System.Windows.Input;
using RefactorTrainer.Core.Models;
using RefactorTrainer.Core.Services;

namespace RefactorTrainer.App.ViewModels;

public sealed record ModeOption(string Id, string Display);

public sealed class MainViewModel : ViewModelBase
{
    private static readonly Random _rng = new();
    private readonly RuleEvaluator _evaluator = new();
    private readonly ClaudeClient _claude = new();
    private readonly AppSettings _settings;
    private ChallengeRepository _repo;

    public MainViewModel(AppSettings settings)
    {
        _settings = settings;
        _repo = ChallengeRepository.LoadWithUserChallenges(AppSettings.UserChallengesFolder);

        ResetCommand = new RelayCommand(ResetToOriginal, () => SelectedChallenge != null);
        EvaluateRulesCommand = new RelayCommand(EvaluateRules, () => SelectedChallenge != null);
        ToggleSolutionCommand = new RelayCommand(ToggleSolution, () => SelectedChallenge != null);
        EvaluateAiCommand = new AsyncRelayCommand(EvaluateAiAsync, () => SelectedChallenge != null);
        RandomCommand = new RelayCommand(PickRandom);

        Modes = new ObservableCollection<ModeOption>(
            _repo.Modes.Select(m => new ModeOption(m, ModeInfo.DisplayName(m))));

        Challenges = new ObservableCollection<Challenge>();

        SelectedMode = Modes.FirstOrDefault();
        RefreshApiKeyStatus();
    }

    // ── 모드 / 챌린지 선택 ────────────────────────────────────────

    public ObservableCollection<ModeOption> Modes { get; }
    public ObservableCollection<Challenge> Challenges { get; }

    public const string AllDifficulties = "전체";
    public IReadOnlyList<string> Difficulties { get; } = new[] { AllDifficulties, "Easy", "Medium", "Hard" };

    private string _selectedDifficulty = AllDifficulties;
    public string SelectedDifficulty
    {
        get => _selectedDifficulty;
        set { if (SetField(ref _selectedDifficulty, value)) ReloadChallengesForMode(); }
    }

    private ModeOption? _selectedMode;
    public ModeOption? SelectedMode
    {
        get => _selectedMode;
        set
        {
            if (SetField(ref _selectedMode, value))
            {
                ModeDescription = value is null ? "" : ModeInfo.Describe(value.Id);
                ReloadChallengesForMode();
            }
        }
    }

    private string _modeDescription = "";
    public string ModeDescription
    {
        get => _modeDescription;
        private set => SetField(ref _modeDescription, value);
    }

    private Challenge? _selectedChallenge;
    public Challenge? SelectedChallenge
    {
        get => _selectedChallenge;
        set
        {
            if (SetField(ref _selectedChallenge, value))
                OnChallengeChanged();
        }
    }

    private void ReloadChallengesForMode()
    {
        Challenges.Clear();
        if (SelectedMode != null)
        {
            foreach (var c in _repo.ByMode(SelectedMode.Id))
                if (DifficultyMatches(c))
                    Challenges.Add(c);
        }
        SelectedChallenge = Challenges.FirstOrDefault();
    }

    private bool DifficultyMatches(Challenge c) =>
        SelectedDifficulty == AllDifficulties || c.Difficulty == SelectedDifficulty;

    private void OnChallengeChanged()
    {
        var c = SelectedChallenge;
        BeforeCode = c?.BeforeCode ?? "";
        SubmissionCode = c?.BeforeCode ?? "";
        DescriptionText = c?.Description ?? "";
        ThemeText = c?.Theme ?? "";
        DifficultyText = c?.Difficulty ?? "";
        ClearResults();
    }

    // ── 코드 영역 ────────────────────────────────────────────────

    private string _beforeCode = "";
    public string BeforeCode { get => _beforeCode; private set => SetField(ref _beforeCode, value); }

    private string _submissionCode = "";
    public string SubmissionCode { get => _submissionCode; set => SetField(ref _submissionCode, value); }

    private string _descriptionText = "";
    public string DescriptionText { get => _descriptionText; private set => SetField(ref _descriptionText, value); }

    private string _themeText = "";
    public string ThemeText { get => _themeText; private set => SetField(ref _themeText, value); }

    private string _difficultyText = "";
    public string DifficultyText { get => _difficultyText; private set => SetField(ref _difficultyText, value); }

    // ── 룰 기반 결과 ─────────────────────────────────────────────

    public ObservableCollection<RuleOutcome> PassedOutcomes { get; } = new();
    public ObservableCollection<RuleOutcome> MissedOutcomes { get; } = new();
    public ObservableCollection<string> Warnings { get; } = new();

    private bool _hasRuleResult;
    public bool HasRuleResult { get => _hasRuleResult; private set => SetField(ref _hasRuleResult, value); }

    private int _ruleScore;
    public int RuleScore { get => _ruleScore; private set => SetField(ref _ruleScore, value); }

    private string _ruleGrade = "";
    public string RuleGrade { get => _ruleGrade; private set => SetField(ref _ruleGrade, value); }

    private string _ruleSummary = "";
    public string RuleSummary { get => _ruleSummary; private set => SetField(ref _ruleSummary, value); }

    public bool HasWarnings => Warnings.Count > 0;

    // ── AI 결과 ──────────────────────────────────────────────────

    private bool _hasAiResult;
    public bool HasAiResult { get => _hasAiResult; private set => SetField(ref _hasAiResult, value); }

    private string _aiMarkdown = "";
    public string AiMarkdown { get => _aiMarkdown; private set => SetField(ref _aiMarkdown, value); }

    // ── 정답 보기 ────────────────────────────────────────────────

    private bool _solutionVisible;
    public bool SolutionVisible { get => _solutionVisible; private set => SetField(ref _solutionVisible, value); }

    public string SolutionText => SelectedChallenge?.ReferenceSolution ?? "";

    // ── 상태 ─────────────────────────────────────────────────────

    private bool _isBusy;
    public bool IsBusy
    {
        get => _isBusy;
        private set
        {
            if (SetField(ref _isBusy, value))
                CommandManager.InvalidateRequerySuggested();
        }
    }

    private string _statusMessage = "준비됨";
    public string StatusMessage { get => _statusMessage; private set => SetField(ref _statusMessage, value); }

    private string _apiKeyStatus = "";
    public string ApiKeyStatus { get => _apiKeyStatus; private set => SetField(ref _apiKeyStatus, value); }

    // ── 커맨드 ───────────────────────────────────────────────────

    public ICommand ResetCommand { get; }
    public ICommand EvaluateRulesCommand { get; }
    public ICommand EvaluateAiCommand { get; }
    public ICommand ToggleSolutionCommand { get; }
    public ICommand RandomCommand { get; }

    private void ResetToOriginal()
    {
        SubmissionCode = SelectedChallenge?.BeforeCode ?? "";
        ClearResults();
        StatusMessage = "원본 코드로 되돌렸습니다.";
    }

    /// <summary>난이도 필터를 만족하는 전체 챌린지 중 하나를 무작위로 선택하고, 모드도 그에 맞게 전환한다.</summary>
    private void PickRandom()
    {
        var pool = _repo.Challenges.Where(DifficultyMatches).ToList();
        if (pool.Count == 0) return;

        var choice = pool[_rng.Next(pool.Count)];

        var mode = Modes.FirstOrDefault(m => m.Id == choice.Mode);
        if (mode != null && !Equals(mode, SelectedMode))
            SelectedMode = mode; // ReloadChallengesForMode 트리거

        var target = Challenges.FirstOrDefault(c => c.Id == choice.Id);
        if (target != null) SelectedChallenge = target;

        StatusMessage = $"🎲 랜덤: [{choice.Difficulty}] {choice.Title}";
    }

    private void EvaluateRules()
    {
        if (SelectedChallenge is null) return;

        var result = _evaluator.Evaluate(SelectedChallenge, SubmissionCode);

        PassedOutcomes.Clear();
        foreach (var o in result.Passed) PassedOutcomes.Add(o);

        MissedOutcomes.Clear();
        foreach (var o in result.Missed) MissedOutcomes.Add(o);

        Warnings.Clear();
        foreach (var w in result.Warnings) Warnings.Add(w);
        OnPropertyChanged(nameof(HasWarnings));

        RuleScore = result.Score;
        RuleGrade = result.Grade;
        RuleSummary = result.Summary;
        HasRuleResult = true;
        StatusMessage = $"룰 기반 평가 완료 — {result.Score}점 ({result.Grade})";
    }

    private async Task EvaluateAiAsync()
    {
        if (SelectedChallenge is null) return;

        var apiKey = _settings.ResolveApiKey();
        if (string.IsNullOrWhiteSpace(apiKey))
        {
            AiMarkdown = "⚠️ API 키가 설정되지 않았습니다.\n\n오른쪽 위 '설정' 버튼에서 ANTHROPIC API 키를 입력하거나, 환경변수 ANTHROPIC_API_KEY를 설정한 뒤 다시 시도하세요.";
            HasAiResult = true;
            StatusMessage = "API 키 미설정";
            return;
        }

        IsBusy = true;
        StatusMessage = $"Claude({_settings.Model})로 평가 중...";
        AiMarkdown = "";
        HasAiResult = false;
        try
        {
            var text = await _claude.EvaluateAsync(SelectedChallenge, SubmissionCode, apiKey, _settings.Model);
            AiMarkdown = text;
            HasAiResult = true;
            StatusMessage = "Claude 평가 완료";
        }
        catch (ClaudeApiException ex)
        {
            AiMarkdown = $"⚠️ {ex.Message}";
            HasAiResult = true;
            StatusMessage = "Claude 평가 실패";
        }
        catch (Exception ex)
        {
            AiMarkdown = $"⚠️ 예기치 못한 오류: {ex.Message}";
            HasAiResult = true;
            StatusMessage = "Claude 평가 실패";
        }
        finally
        {
            IsBusy = false;
        }
    }

    private void ToggleSolution()
    {
        SolutionVisible = !SolutionVisible;
        OnPropertyChanged(nameof(SolutionText));
        StatusMessage = SolutionVisible ? "모범 답안을 표시합니다." : "모범 답안을 숨겼습니다.";
    }

    private void ClearResults()
    {
        HasRuleResult = false;
        RuleScore = 0;
        RuleGrade = "";
        RuleSummary = "";
        PassedOutcomes.Clear();
        MissedOutcomes.Clear();
        Warnings.Clear();
        OnPropertyChanged(nameof(HasWarnings));
        HasAiResult = false;
        AiMarkdown = "";
        SolutionVisible = false;
        OnPropertyChanged(nameof(SolutionText));
    }

    /// <summary>설정 창이 닫힌 뒤 호출 — API 키 상태 갱신 및 사용자 챌린지 재로드.</summary>
    public void OnSettingsChanged()
    {
        RefreshApiKeyStatus();

        var currentId = SelectedChallenge?.Id;
        var currentModeId = SelectedMode?.Id;

        _repo = ChallengeRepository.LoadWithUserChallenges(AppSettings.UserChallengesFolder);

        Modes.Clear();
        foreach (var m in _repo.Modes)
            Modes.Add(new ModeOption(m, ModeInfo.DisplayName(m)));

        SelectedMode = Modes.FirstOrDefault(m => m.Id == currentModeId) ?? Modes.FirstOrDefault();

        if (currentId != null)
        {
            var restore = Challenges.FirstOrDefault(c => c.Id == currentId);
            if (restore != null) SelectedChallenge = restore;
        }
    }

    private void RefreshApiKeyStatus()
    {
        bool hasKey = !string.IsNullOrWhiteSpace(_settings.ResolveApiKey());
        ApiKeyStatus = hasKey
            ? $"API 키: 설정됨 · 모델 {_settings.Model}"
            : "API 키: 미설정 (Claude 평가 불가)";
    }
}
