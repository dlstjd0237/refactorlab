using System.Diagnostics;
using System.IO;
using System.Windows;
using RefactorTrainer.Core.Services;

namespace RefactorTrainer.App;

public partial class SettingsWindow : Window
{
    private readonly AppSettings _settings;

    public SettingsWindow(AppSettings settings)
    {
        InitializeComponent();
        _settings = settings;

        PwApiKey.Password = _settings.ApiKey;
        TbModel.Text = string.IsNullOrWhiteSpace(_settings.Model) ? ClaudeClient.DefaultModel : _settings.Model;
        CbUseClaude.IsChecked = _settings.UseClaude;
        TbFolder.Text = AppSettings.UserChallengesFolder;
    }

    private void OnSaveClick(object sender, RoutedEventArgs e)
    {
        _settings.ApiKey = PwApiKey.Password?.Trim() ?? "";
        _settings.Model = string.IsNullOrWhiteSpace(TbModel.Text) ? ClaudeClient.DefaultModel : TbModel.Text.Trim();
        _settings.UseClaude = CbUseClaude.IsChecked ?? false;
        DialogResult = true;
    }

    private void OnCancelClick(object sender, RoutedEventArgs e) => DialogResult = false;

    private void OnOpenFolderClick(object sender, RoutedEventArgs e)
    {
        try
        {
            Directory.CreateDirectory(AppSettings.UserChallengesFolder);
            Process.Start(new ProcessStartInfo
            {
                FileName = AppSettings.UserChallengesFolder,
                UseShellExecute = true
            });
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, $"폴더를 열지 못했습니다: {ex.Message}", "설정",
                MessageBoxButton.OK, MessageBoxImage.Warning);
        }
    }
}
