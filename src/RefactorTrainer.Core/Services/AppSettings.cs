using System.Text.Json;

namespace RefactorTrainer.Core.Services;

/// <summary>
/// 사용자 설정. %APPDATA%\RefactorTrainer\settings.json 에 저장된다.
/// API 키는 평문 저장되므로(로컬 개발 도구), 공용 PC에서는 환경변수 사용을 권장.
/// </summary>
public sealed class AppSettings
{
    public string ApiKey { get; set; } = "";
    public string Model { get; set; } = ClaudeClient.DefaultModel;
    public bool UseClaude { get; set; } = false;

    public static string ConfigDirectory =>
        Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
            "RefactorTrainer");

    public static string ConfigPath => Path.Combine(ConfigDirectory, "settings.json");

    /// <summary>사용자 추가 챌린지(JSON)를 두는 폴더.</summary>
    public static string UserChallengesFolder => Path.Combine(ConfigDirectory, "challenges");

    /// <summary>
    /// 실제 사용할 API 키. 설정값이 비어 있으면 환경변수 ANTHROPIC_API_KEY로 폴백.
    /// </summary>
    public string ResolveApiKey()
    {
        if (!string.IsNullOrWhiteSpace(ApiKey))
            return ApiKey.Trim();
        return Environment.GetEnvironmentVariable("ANTHROPIC_API_KEY")?.Trim() ?? "";
    }

    public static AppSettings Load()
    {
        try
        {
            if (File.Exists(ConfigPath))
            {
                var json = File.ReadAllText(ConfigPath);
                var loaded = JsonSerializer.Deserialize<AppSettings>(json);
                if (loaded is not null)
                {
                    if (string.IsNullOrWhiteSpace(loaded.Model))
                        loaded.Model = ClaudeClient.DefaultModel;
                    return loaded;
                }
            }
        }
        catch
        {
            // 손상된 설정 파일은 무시하고 기본값 사용.
        }
        return new AppSettings();
    }

    public void Save()
    {
        Directory.CreateDirectory(ConfigDirectory);
        var json = JsonSerializer.Serialize(this, new JsonSerializerOptions { WriteIndented = true });
        File.WriteAllText(ConfigPath, json);
    }
}
