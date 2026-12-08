using System.Diagnostics;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using AgentCli.Extensions.AI;
using RefactorTrainer.Core.Services;
using Wpf.Ui.Controls;
using MessageBox = System.Windows.MessageBox;
using MessageBoxButton = System.Windows.MessageBoxButton;

namespace RefactorTrainer.App;

public partial class SettingsWindow : FluentWindow
{
    private readonly AppSettings _settings;
    private IReadOnlyList<AgentModel> _models = [];
    private string _effort;

    public SettingsWindow(AppSettings settings)
    {
        InitializeComponent();
        _settings = settings;
        _effort = settings.Effort;

        CbModel.Text = _settings.Model;
        CbEffort.SelectionChanged += (_, _) => { if (CbEffort.SelectedValue is string effort) _effort = effort; };
        RefreshEfforts();
        CbAgent.ItemsSource = AiAgent.Names;
        CbAgent.SelectedValue = _settings.Agent;
        TbFolder.Text = AppSettings.UserChallengesFolder;
        TbPacksFolder.Text = AppSettings.PacksFolder;
        RbLight.IsChecked = _settings.Theme == AppSettings.ThemeLight;
        RbDark.IsChecked = _settings.Theme == AppSettings.ThemeDark;
        RbSystem.IsChecked = RbLight.IsChecked != true && RbDark.IsChecked != true;
    }

    private string SelectedAgent => CbAgent.SelectedValue as string ?? AiAgent.Claude;

    private async void OnAgentChanged(object sender, SelectionChangedEventArgs e)
    {
        var agentId = SelectedAgent;
        var typedModel = CbModel.Text;
        TbStatus.Text = "확인 중...";
        _models = [];
        CbModel.ItemsSource = null;
        CbModel.Text = agentId == _settings.Agent ? typedModel : "";
        RefreshEfforts();
        try
        {
            var agent = AiAgent.Create(agentId);
            var status = await agent.GetStatusAsync();
            if (agentId != SelectedAgent) return;
            TbStatus.Text = !status.IsInstalled ? "설치 안 됨" : status.IsLoggedIn ? $"로그인됨 · 버전 {status.Version}" : "로그인 필요";
            if (status.IsLoggedIn)
            {
                var models = await agent.GetModelsAsync();
                if (agentId != SelectedAgent) return;
                var text = CbModel.Text;
                _models = models;
                CbModel.ItemsSource = models;
                CbModel.Text = text;
                RefreshEfforts();
            }
        }
        catch (Exception ex)
        {
            if (agentId == SelectedAgent) TbStatus.Text = AiAgent.DescribeError(ex);
        }
    }

    private void OnModelChanged(object sender, SelectionChangedEventArgs e) =>
        Dispatcher.BeginInvoke(RefreshEfforts); // 선택 직후에는 Text 가 아직 예전 값

    private void OnModelEdited(object sender, RoutedEventArgs e) => RefreshEfforts();

    /// <summary>고른 모델(비었으면 기본 모델)이 지원하는 effort 만 보여 준다.</summary>
    private void RefreshEfforts()
    {
        var modelId = CbModel.Text?.Trim();
        var model = _models.FirstOrDefault(m => m.Id == modelId) ?? _models.FirstOrDefault(m => m.IsDefault) ?? _models.FirstOrDefault();
        var efforts = model?.SupportedEfforts.ToList() ?? [];
        if (_models.Count == 0 && _effort != "") efforts.Add(_effort); // 목록을 못 가져와도 저장된 값은 유지

        var defaultLabel = model?.DefaultEffort is { } defaultEffort ? $"기본 ({defaultEffort})" : "기본";
        var effort = _effort;
        CbEffort.ItemsSource = new[] { new KeyValuePair<string, string>("", defaultLabel) }
            .Concat(efforts.Select(e => new KeyValuePair<string, string>(e, e)))
            .ToList();
        CbEffort.SelectedValue = efforts.Contains(effort) ? effort : "";
        _effort = (string)CbEffort.SelectedValue;
    }

    private void OnLoginClick(object sender, RoutedEventArgs e)
    {
        try
        {
            AiAgent.Create(SelectedAgent).OpenLoginWindow();
            TbStatus.Text = "로그인 창에서 로그인을 마친 뒤 이 창을 저장하고 다시 여세요.";
        }
        catch (Exception ex)
        {
            TbStatus.Text = AiAgent.DescribeError(ex);
        }
    }

    private void OnSaveClick(object sender, RoutedEventArgs e)
    {
        _settings.Agent = SelectedAgent;
        _settings.Model = CbModel.Text?.Trim() ?? "";
        _settings.Effort = _effort;
        _settings.Theme = RbLight.IsChecked == true ? AppSettings.ThemeLight
            : RbDark.IsChecked == true ? AppSettings.ThemeDark
            : AppSettings.ThemeSystem;
        DialogResult = true;
    }

    private void OnCancelClick(object sender, RoutedEventArgs e) => DialogResult = false;

    private void OnOpenFolderClick(object sender, RoutedEventArgs e) => OpenInExplorer(AppSettings.UserChallengesFolder, isFolder: true);

    private void OnOpenPacksFolderClick(object sender, RoutedEventArgs e) => OpenInExplorer(AppSettings.PacksFolder, isFolder: true);

    /// <summary>packs\solid\PACK.md 예시를 만들고(있으면 그대로) 연다. 창을 닫으면 팩 목록에 반영된다.</summary>
    private void OnCreateSamplePackClick(object sender, RoutedEventArgs e)
    {
        try
        {
            OpenInExplorer(TrainingPacks.CreateSample(AppSettings.PacksFolder), isFolder: false);
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, $"예시 팩을 만들지 못했습니다: {ex.Message}", "설정",
                MessageBoxButton.OK, MessageBoxImage.Warning);
        }
    }

    private void OpenInExplorer(string path, bool isFolder)
    {
        try
        {
            if (isFolder) Directory.CreateDirectory(path);
            Process.Start(new ProcessStartInfo { FileName = path, UseShellExecute = true });
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, $"열지 못했습니다: {ex.Message}", "설정",
                MessageBoxButton.OK, MessageBoxImage.Warning);
        }
    }
}
