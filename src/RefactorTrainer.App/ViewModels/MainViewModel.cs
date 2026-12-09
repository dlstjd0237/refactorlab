using System.Collections.ObjectModel;
using System.Text;
using System.Windows.Input;
using Microsoft.Extensions.AI;
using RefactorTrainer.Core.Localization;
using RefactorTrainer.Core.Models;
using RefactorTrainer.Core.Services;

namespace RefactorTrainer.App.ViewModels;

public sealed record ModeOption(string Id, string Display);

/// <summary>출제할 기법(항목). Technique 이 null 이면 팩 안에서 무작위.</summary>
public sealed record TechniqueOption(string Display, RefactoringTechnique? Technique);

/// <summary>모범답안 대화 한 줄(Text 는 마크다운).</summary>
public sealed record ChatLine(string Speaker, string Text, bool IsUser, bool IsError = false);

public sealed class MainViewModel : ViewModelBase
{
    private static readonly Random _rng = new();
    private readonly RuleEvaluator _evaluator = new();
    private readonly AppSettings _settings;
    private ChallengeRepository _repo;
    private readonly List<ChatMessage> _solutionConversation = new();
    private CancellationTokenSource? _aiCancel;
    private bool _aiTiedToProblem;

    /// <summary>문제를 옮겨 다녀도 풀던 코드를 잃지 않게 Id 별로 둔다.</summary>
    private readonly Dictionary<string, string> _drafts = new();
    private string? _loadedId;
    private bool _refilling;

    /// <summary>새 결과를 보여 줄 때(채점·문제 바꿈) — 결과 패널을 맨 위로 올리는 데 쓴다.</summary>
    public event Action? ResultsShown;

    public MainViewModel(AppSettings settings)
    {
        _settings = settings;
        LoadPacks(); // 모드 이름표에 팩이 필요하므로 문제보다 먼저
        _repo = ChallengeRepository.LoadWithUserChallenges(AppSettings.UserChallengesFolder);

        ResetCommand = new RelayCommand(ResetToOriginal, () => SelectedChallenge != null);
        EvaluateRulesCommand = new RelayCommand(EvaluateRules, () => SelectedChallenge is { Rules.Count: > 0 });
        ToggleSolutionCommand = new RelayCommand(ToggleSolution, () => SelectedChallenge != null && (HasRuleResult || HasAiScore || SolutionVisible));
        EvaluateAiCommand = new AsyncRelayCommand(EvaluateAiAsync, () => SelectedChallenge != null && !IsBusy);
        GenerateCommand = new AsyncRelayCommand(GenerateAsync, () => !IsBusy);
        SendSolutionChatCommand = new AsyncRelayCommand(SendSolutionChatAsync,
            () => SolutionVisible && !IsBusy && !string.IsNullOrWhiteSpace(SolutionChatInput));
        CancelAiCommand = new RelayCommand(() => _aiCancel?.Cancel(), () => IsBusy);
        RandomCommand = new RelayCommand(PickRandom);
        ReloadPacksCommand = new RelayCommand(ReloadPacks, () => !IsBusy);

        Modes = new ObservableCollection<ModeOption>(
            _repo.Modes.Select(m => new ModeOption(m, ModeInfo.DisplayName(m))));

        Challenges = new ObservableCollection<Challenge>();

        SelectedMode = Modes.FirstOrDefault();
        _ = RefreshAiStatusAsync();
    }

    // ── 모드 / 챌린지 선택 ────────────────────────────────────────

    public ObservableCollection<ModeOption> Modes { get; }
    public ObservableCollection<Challenge> Challenges { get; }

    /// <summary>난이도 필터의 "전체" 항목. 언어는 시작할 때 정해지므로 지금 언어의 문장을 그대로 구분값으로 쓴다(Easy/Medium/Hard 와 겹치지 않음).</summary>
    public static string AllDifficulties => Loc.T("main.difficulty.all");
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

    /// <summary>목록을 다시 채운다. 지금 문제가 남아 있으면 그대로 고른다.</summary>
    private void ReloadChallengesForMode()
    {
        var keepId = _loadedId;
        var outer = _refilling;
        _refilling = true;
        Challenges.Clear();
        if (SelectedMode != null)
        {
            foreach (var c in _repo.ByMode(SelectedMode.Id))
                if (DifficultyMatches(c))
                    Challenges.Add(c);
        }
        _refilling = outer;
        var target = Challenges.FirstOrDefault(c => c.Id == keepId) ?? Challenges.FirstOrDefault();
        if (ReferenceEquals(_selectedChallenge, target)) OnChallengeChanged(); // 빈 목록 등 선택이 그대로여도 화면은 갱신
        else SelectedChallenge = target;
    }

    private bool DifficultyMatches(Challenge c) =>
        SelectedDifficulty == AllDifficulties || c.Difficulty == SelectedDifficulty;

    private void OnChallengeChanged()
    {
        if (_refilling) return; // 목록을 다시 채우는 동안 잠깐 비는 선택

        var c = SelectedChallenge;
        BeforeCode = c?.BeforeCode ?? "";
        DescriptionText = c is null
            ? Loc.T("vm.noChallenges")
            : c.Description.Replace("\n", "  \n"); // 마크다운에서도 줄바꿈 유지
        ThemeText = c?.Theme ?? "";
        DifficultyText = c?.Difficulty ?? "";
        CodeLanguageText = c is null ? "" : CodeLanguages.Name(c.CodeLanguage);
        OnPropertyChanged(nameof(SolutionText));
        OnPropertyChanged(nameof(SavedFileAction));
        if (c is not null && c.Id == _loadedId) return; // 같은 문제를 다시 읽음: 풀던 코드·결과 유지

        if (_loadedId != null) _drafts[_loadedId] = SubmissionCode;
        if (_aiTiedToProblem) _aiCancel?.Cancel();
        _loadedId = c?.Id;
        SubmissionCode = c is null ? "" : _drafts.GetValueOrDefault(c.Id, c.BeforeCode);
        ClearResults();
        StatusMessage = Loc.T("vm.status.ready");
        ResultsShown?.Invoke();
    }

    // ── AI 출제 ──────────────────────────────────────────────────

    /// <summary>출제 팩: 내장 「리팩터링 2판」 + packs 폴더의 PACK.md.</summary>
    public ObservableCollection<TrainingPack> Packs { get; } = new();

    private TrainingPack? _selectedPack;
    public TrainingPack? SelectedPack
    {
        get => _selectedPack;
        set
        {
            if (!SetField(ref _selectedPack, value)) return;
            Techniques.Clear();
            if (value is null) return;
            Techniques.Add(new TechniqueOption(Loc.T(value.IsBuiltIn ? "vm.technique.randomBuiltIn" : "vm.technique.randomPack"), null));
            foreach (var t in value.Techniques)
                Techniques.Add(new TechniqueOption(TechniqueLabel(value, t), t));
            SelectedTechnique = Techniques[0];
        }
    }

    private static string TechniqueLabel(TrainingPack pack, RefactoringTechnique t) =>
        pack.IsBuiltIn ? (t.ChapterNumber is { } n ? $"{Loc.T("catalog.chapterShort", n)} · {t.LocalizedName}" : t.LocalizedName)
        : t.Chapter == pack.Name ? t.LocalizedName
        : $"{t.Chapter} · {t.LocalizedName}";

    public ObservableCollection<TechniqueOption> Techniques { get; } = new();

    private TechniqueOption? _selectedTechnique;
    public TechniqueOption? SelectedTechnique { get => _selectedTechnique; set => SetField(ref _selectedTechnique, value); }

    /// <summary>packs 폴더를 읽는다. 지금 고른 팩은 그대로 두고, 읽지 못한 팩은 이유를 돌려준다.</summary>
    private List<string> LoadPacks()
    {
        var errors = new List<string>();
        var packs = TrainingPacks.Load(AppSettings.PacksFolder, errors);
        var keepId = SelectedPack?.Id;
        Packs.Clear();
        foreach (var p in packs) Packs.Add(p);
        _selectedPack = null; // 같은 팩이어도 항목 목록을 새로 채우게
        SelectedPack = Packs.FirstOrDefault(p => p.Id == keepId) ?? Packs[0];
        return errors;
    }

    private void ReloadPacks()
    {
        if (IsBusy) return; // AI 작업 중에 목록을 바꾸지 않는다(설정 창을 닫을 때도 여기로 옴)
        var errors = LoadPacks();
        ReloadRepository(SelectedMode?.Id, SelectedChallenge?.Id);
        StatusMessage = errors.Count == 0
            ? Loc.T("vm.status.packsLoaded", Packs.Count - 1)
            : Loc.T("vm.status.packsFailed", string.Join(" / ", errors));
    }

    public IReadOnlyList<string> GenerateDifficulties { get; } = new[] { "Easy", "Medium", "Hard" };

    private string _generateDifficulty = "Medium";
    public string GenerateDifficulty { get => _generateDifficulty; set => SetField(ref _generateDifficulty, value); }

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

    private string _codeLanguageText = "";
    public string CodeLanguageText { get => _codeLanguageText; private set => SetField(ref _codeLanguageText, value); }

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

    // ── AI 채점 결과 ─────────────────────────────────────────────

    private bool _hasAiResult;
    public bool HasAiResult { get => _hasAiResult; private set => SetField(ref _hasAiResult, value); }

    private bool _hasAiScore;
    public bool HasAiScore { get => _hasAiScore; private set => SetField(ref _hasAiScore, value); }

    private int _aiScore;
    public int AiScore { get => _aiScore; private set => SetField(ref _aiScore, value); }

    private string _aiGrade = "";
    public string AiGrade { get => _aiGrade; private set => SetField(ref _aiGrade, value); }

    private string _aiSummary = "";
    public string AiSummary { get => _aiSummary; private set => SetField(ref _aiSummary, value); }

    private string _aiMarkdown = "";
    public string AiMarkdown { get => _aiMarkdown; private set => SetField(ref _aiMarkdown, value); }

    // ── 모범 답안 ────────────────────────────────────────────────

    private bool _solutionVisible;
    public bool SolutionVisible { get => _solutionVisible; private set => SetField(ref _solutionVisible, value); }

    public string SolutionText => SelectedChallenge?.ReferenceSolution ?? "";

    public ObservableCollection<ChatLine> SolutionChat { get; } = new();

    private string _solutionChatInput = "";
    public string SolutionChatInput { get => _solutionChatInput; set => SetField(ref _solutionChatInput, value); }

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

    private string _statusMessage = Loc.T("vm.status.ready");
    public string StatusMessage { get => _statusMessage; private set => SetField(ref _statusMessage, value); }

    private string _aiStatus = "";
    public string AiStatus { get => _aiStatus; private set => SetField(ref _aiStatus, value); }

    // ── 커맨드 ───────────────────────────────────────────────────

    public ICommand ResetCommand { get; }
    public ICommand EvaluateRulesCommand { get; }
    public ICommand EvaluateAiCommand { get; }
    public ICommand ToggleSolutionCommand { get; }
    public ICommand GenerateCommand { get; }
    public ICommand SendSolutionChatCommand { get; }
    public ICommand CancelAiCommand { get; }
    public ICommand RandomCommand { get; }
    public ICommand ReloadPacksCommand { get; }

    private void ResetToOriginal()
    {
        SubmissionCode = SelectedChallenge?.BeforeCode ?? "";
        ClearResults();
        StatusMessage = Loc.T("vm.status.reset");
    }

    /// <summary>난이도 필터를 만족하는 전체 챌린지 중 하나를 무작위로 선택하고, 모드도 그에 맞게 전환한다.</summary>
    private void PickRandom()
    {
        var pool = _repo.Challenges.Where(DifficultyMatches).ToList();
        if (pool.Count == 0) return;

        var choice = pool[_rng.Next(pool.Count)];
        Select(choice.Mode, choice.Id);
        StatusMessage = Loc.T("vm.status.random", choice.Difficulty, choice.Title);
    }

    private void Select(string modeId, string challengeId)
    {
        var mode = Modes.FirstOrDefault(m => m.Id == modeId);
        if (mode != null && !Equals(mode, SelectedMode))
            SelectedMode = mode; // ReloadChallengesForMode 트리거

        var target = Challenges.FirstOrDefault(c => c.Id == challengeId);
        if (target != null) SelectedChallenge = target;
    }

    private void EvaluateRules()
    {
        if (SelectedChallenge is null) return;
        if (IsUnchanged(SelectedChallenge))
        {
            StatusMessage = Loc.T("vm.status.unchangedRules");
            return;
        }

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
        ResultsShown?.Invoke();
        StatusMessage = Loc.T("vm.status.rulesDone", result.Score, result.Grade);
    }

    /// <summary>AI 호출 공통: 바쁨 표시·중지·오류 메시지.</summary>
    /// <param name="tiedToProblem">지금 문제에 대한 요청(채점·대화)이면 문제를 바꿀 때 중지한다.</param>
    private async Task RunAiAsync(string busyMessage, bool tiedToProblem, Func<AiTrainer, CancellationToken, Task> work,
        Action<string> onError)
    {
        IsBusy = true;
        _aiTiedToProblem = tiedToProblem;
        StatusMessage = busyMessage;
        _aiCancel = new CancellationTokenSource();
        try
        {
            var trainer = new AiTrainer(AiAgent.Create(_settings.Agent).Chat, _settings.Model, _settings.Effort);
            await work(trainer, _aiCancel.Token);
        }
        catch (OperationCanceledException)
        {
            StatusMessage = Loc.T("vm.status.aiCanceled");
        }
        catch (Exception ex)
        {
            onError(AiAgent.DescribeError(ex));
            StatusMessage = Loc.T("vm.status.aiFailed");
        }
        finally
        {
            _aiCancel.Dispose();
            _aiCancel = null;
            _aiTiedToProblem = false;
            IsBusy = false;
        }
    }

    private async Task GenerateAsync()
    {
        var pack = SelectedPack ?? TrainingPacks.Refactoring2;
        var technique = SelectedTechnique?.Technique ?? pack.Techniques[_rng.Next(pack.Techniques.Count)];
        var difficulty = GenerateDifficulty;

        await RunAiAsync(Loc.T("vm.status.generating", pack.Name, technique.LocalizedName, difficulty), tiedToProblem: false, async (trainer, ct) =>
        {
            var existingTitles = _repo.ByMode(pack.Mode)
                .Where(c => c.Theme == technique.DisplayName)
                .Select(c => c.Title);
            var challenge = await trainer.GenerateAsync(pack, technique, difficulty, existingTitles, ct);

            ChallengeRepository.Save(challenge, AppSettings.UserChallengesFolder);
            SelectedDifficulty = AllDifficulties;
            ReloadRepository(pack.Mode, challenge.Id);
            StatusMessage = Loc.T("vm.status.generated", challenge.Title);
        }, error => StatusMessage = $"⚠️ {error}");
    }

    private async Task EvaluateAiAsync()
    {
        if (SelectedChallenge is not { } challenge) return;

        if (IsUnchanged(challenge))
        {
            StatusMessage = Loc.T("vm.status.unchangedAi");
            return;
        }

        var submission = SubmissionCode;
        await RunAiAsync(Loc.T("vm.status.grading", AiAgent.Names[_settings.Agent]), tiedToProblem: true, async (trainer, ct) =>
        {
            var grade = await trainer.GradeAsync(challenge, submission, ct);
            if (SelectedChallenge?.Id != challenge.Id) return;

            AiScore = grade.Score;
            AiGrade = grade.Grade;
            AiSummary = grade.Summary;
            AiMarkdown = FormatExplanation(grade, challenge.Rubric);
            HasAiScore = true;
            HasAiResult = true;
            ResultsShown?.Invoke();

            // 성적 → 해설 → 모범답안 순서로 보여 준다.
            ShowSolution();
            StatusMessage = Loc.T("vm.status.graded", grade.Score, grade.Grade);
        }, error =>
        {
            if (SelectedChallenge?.Id != challenge.Id) return;
            AiMarkdown = $"⚠️ {error}";
            HasAiScore = false;
            HasAiResult = true;
        });
    }

    private bool IsUnchanged(Challenge challenge) =>
        CodeSanitizer.Normalize(SubmissionCode) == CodeSanitizer.Normalize(challenge.BeforeCode);

    private static string FormatExplanation(AiGrade grade, string? rubric)
    {
        var text = new StringBuilder();
        AppendSection(text, Loc.T("vm.explain.good"), grade.Good);
        AppendSection(text, Loc.T("vm.explain.missing"), grade.Missing);
        text.AppendLine("---").AppendLine().AppendLine(grade.Explanation);
        if (!string.IsNullOrWhiteSpace(rubric))
            text.AppendLine().AppendLine("#### " + Loc.T("vm.explain.rubric")).AppendLine(rubric.Replace("\n", "  \n"));
        return text.ToString().TrimEnd();
    }

    private static void AppendSection(StringBuilder text, string title, List<string> items)
    {
        if (items.Count == 0) return;
        text.AppendLine($"#### {title}");
        foreach (var item in items) text.AppendLine($"- {item}");
        text.AppendLine();
    }

    private async Task SendSolutionChatAsync()
    {
        if (SelectedChallenge is not { } challenge) return;

        var message = SolutionChatInput.Trim();
        SolutionChatInput = "";
        _solutionConversation.Add(new ChatMessage(ChatRole.User, message));
        SolutionChat.Add(new ChatLine(Loc.T("vm.chat.me"), message, IsUser: true));

        await RunAiAsync(Loc.T("vm.status.reviewing"), tiedToProblem: true, async (trainer, ct) =>
        {
            var revision = await trainer.ReviseSolutionAsync(challenge, _solutionConversation, ct);
            if (SelectedChallenge is not { } current || current.Id != challenge.Id) return;

            _solutionConversation.Add(new ChatMessage(ChatRole.Assistant, revision.Reply));
            SolutionChat.Add(new ChatLine("AI", revision.Reply, IsUser: false));

            if (revision.RevisedCode is { } code)
            {
                current.ReferenceSolution = code;
                ChallengeRepository.Save(current, AppSettings.UserChallengesFolder);
                OnPropertyChanged(nameof(SolutionText));
                OnPropertyChanged(nameof(SavedFileAction));
                StatusMessage = Loc.T("vm.status.solutionRevised");
            }
            else
            {
                StatusMessage = Loc.T("vm.status.solutionReply");
            }
        }, error => SolutionChat.Add(new ChatLine(Loc.T("vm.chat.error"), error, IsUser: false, IsError: true)));

        // 답을 못 받은 질문(실패·중지)은 대화에서 빼서 다음 질문에 섞이지 않게 한다.
        if (_solutionConversation.Count > 0 && _solutionConversation[^1].Role == ChatRole.User)
            _solutionConversation.RemoveAt(_solutionConversation.Count - 1);
    }

    private void ToggleSolution()
    {
        if (SolutionVisible)
        {
            SolutionVisible = false;
            StatusMessage = Loc.T("vm.status.solutionHidden");
        }
        else
        {
            ShowSolution();
            StatusMessage = Loc.T("vm.status.solutionShown");
        }
    }

    private void ShowSolution()
    {
        SolutionVisible = true;
        OnPropertyChanged(nameof(SolutionText));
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
        HasAiScore = false;
        AiMarkdown = "";
        SolutionVisible = false;
        _solutionConversation.Clear();
        SolutionChat.Clear();
        SolutionChatInput = "";
        OnPropertyChanged(nameof(SolutionText));
    }

    /// <summary>설정 창이 닫힌 뒤 호출 — AI 상태 갱신 및 사용자 챌린지 재로드.</summary>
    public void OnSettingsChanged()
    {
        _ = RefreshAiStatusAsync();
        ReloadPacks();
    }

    /// <summary>저장 폴더를 다시 읽는다. 지금 문제는 그대로 두고(풀던 코드·결과 유지), challengeId 가 오면 그 문제로 옮긴다.</summary>
    private void ReloadRepository(string? modeId, string? challengeId)
    {
        _repo = ChallengeRepository.LoadWithUserChallenges(AppSettings.UserChallengesFolder);

        var modes = _repo.Modes.Select(m => new ModeOption(m, ModeInfo.DisplayName(m))).ToList();
        if (!modes.SequenceEqual(Modes)) // 팩 이름이 바뀐 경우도 다시 채운다
        {
            _refilling = true;
            Modes.Clear();
            foreach (var m in modes)
                Modes.Add(m);
            _refilling = false;
        }

        _selectedMode = null; // 같은 모드여도 목록을 새로 채우게
        SelectedMode = Modes.FirstOrDefault(m => m.Id == modeId) ?? Modes.FirstOrDefault();

        if (challengeId != null && Challenges.FirstOrDefault(c => c.Id == challengeId) is { } restore)
            SelectedChallenge = restore;
    }

    /// <summary>저장 파일이 있는 문제에서: AI 가 만든 문제는 지우고, 내장 문제는 고친 모범답안을 원래대로.</summary>
    public string? SavedFileAction =>
        SelectedChallenge is { } c && ChallengeRepository.SavedFile(c, AppSettings.UserChallengesFolder) != null
            ? Loc.T(BuiltInChallenges.All.Any(b => b.Id == c.Id) ? "vm.savedAction.revert" : "vm.savedAction.delete")
            : null;

    public void DeleteSavedFile()
    {
        if (SelectedChallenge is not { } c || ChallengeRepository.SavedFile(c, AppSettings.UserChallengesFolder) is not { } path)
            return;

        bool isBuiltIn = BuiltInChallenges.All.Any(b => b.Id == c.Id);
        System.IO.File.Delete(path);
        if (!isBuiltIn) _drafts.Remove(c.Id);
        ReloadRepository(SelectedMode?.Id, null);
        StatusMessage = isBuiltIn ? Loc.T("vm.status.solutionReverted") : Loc.T("vm.status.challengeDeleted", c.Title);
    }

    private async Task RefreshAiStatusAsync()
    {
        var name = AiAgent.Names[_settings.Agent];
        var model = (string.IsNullOrWhiteSpace(_settings.Model) ? Loc.T("ai.defaultModel") : _settings.Model)
                    + (string.IsNullOrWhiteSpace(_settings.Effort) ? "" : $" · effort {_settings.Effort}");
        AiStatus = $"AI: {name} · {model} · {Loc.T("ai.state.checking")}";
        string state;
        try
        {
            var status = await AiAgent.Create(_settings.Agent).GetStatusAsync();
            state = !status.IsInstalled ? Loc.T("ai.state.notInstalled")
                : status.IsLoggedIn ? Loc.T("ai.state.loggedIn")
                : Loc.T("ai.state.loginRequired");
        }
        catch (Exception ex)
        {
            state = AiAgent.DescribeError(ex);
        }
        AiStatus = $"AI: {name} · {model} · {state}";
    }
}
