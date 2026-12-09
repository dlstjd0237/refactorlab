using System.Text.Json;

namespace RefactorTrainer.Core.Services;

/// <summary>사용자 설정. %APPDATA%\RefactorTrainer\settings.json 에 저장된다.</summary>
public sealed class AppSettings
{
    /// <summary>"claude" | "codex" (<see cref="AiAgent.Names"/>).</summary>
    public string Agent { get; set; } = AiAgent.Claude;

    /// <summary>비우면 CLI 기본 모델.</summary>
    public string Model { get; set; } = "";

    /// <summary>생각 강도(low·medium·high 등, 모델마다 다름). 비우면 모델 기본값.</summary>
    public string Effort { get; set; } = "";

    /// <summary>UI·AI 답변 언어: "en"(기본) | "ko" | "zh-CN" | "ja" (<see cref="Localization.Loc.Languages"/>).</summary>
    public string Language { get; set; } = Localization.Loc.Default;

    public const string ThemeSystem = "system";
    public const string ThemeLight = "light";
    public const string ThemeDark = "dark";

    /// <summary>"system"(Windows 설정 따라감) | "light" | "dark".</summary>
    public string Theme { get; set; } = ThemeSystem;

    public static string ConfigDirectory =>
        Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
            "RefactorTrainer");

    public static string ConfigPath => Path.Combine(ConfigDirectory, "settings.json");

    /// <summary>사용자 추가 챌린지(JSON)를 두는 폴더.</summary>
    public static string UserChallengesFolder => Path.Combine(ConfigDirectory, "challenges");

    /// <summary>출제 팩 폴더. 팩 하나 = 하위 폴더 하나 + PACK.md.</summary>
    public static string PacksFolder => Path.Combine(ConfigDirectory, "packs");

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
                    if (!AiAgent.Names.ContainsKey(loaded.Agent))
                        loaded.Agent = AiAgent.Claude;
                    // 언어 칸이 없는 설정 = 한국어만 있던 버전에서 쓰던 사용자 → 한국어 유지
                    loaded.Language = json.Contains("\"Language\"")
                        ? Localization.Loc.Normalize(loaded.Language)
                        : Localization.Loc.Korean;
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
