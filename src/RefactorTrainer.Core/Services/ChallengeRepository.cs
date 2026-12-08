using System.Text.Json;
using System.Text.Json.Serialization;
using RefactorTrainer.Core.Models;

namespace RefactorTrainer.Core.Services;

/// <summary>
/// 챌린지 모음. 내장 챌린지(코드 정의)와 사용자 추가 JSON 챌린지를 합쳐 제공한다.
/// </summary>
public sealed class ChallengeRepository
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true,
        ReadCommentHandling = JsonCommentHandling.Skip,
        AllowTrailingCommas = true,
        Converters = { new JsonStringEnumConverter(JsonNamingPolicy.CamelCase, allowIntegerValues: false) }
    };

    public IReadOnlyList<Challenge> Challenges { get; }

    public ChallengeRepository(IEnumerable<Challenge> challenges)
        => Challenges = challenges.ToList();

    /// <summary>내장 챌린지만 로드.</summary>
    public static ChallengeRepository LoadBuiltIn()
        => new(BuiltInChallenges.All);

    /// <summary>
    /// 내장 챌린지 + 지정 폴더의 *.json 사용자 챌린지를 합쳐 로드.
    /// 같은 Id 의 사용자 챌린지는 내장 챌린지를 대신한다(모범답안을 고쳐 저장한 경우).
    /// 폴더가 없거나 파일이 깨졌으면 조용히 건너뛴다.
    /// </summary>
    public static ChallengeRepository LoadWithUserChallenges(string? userFolder)
    {
        var all = new List<Challenge>(BuiltInChallenges.All);

        if (!string.IsNullOrWhiteSpace(userFolder) && Directory.Exists(userFolder))
        {
            foreach (var file in Directory.EnumerateFiles(userFolder, "*.json"))
            {
                try
                {
                    foreach (var c in LoadFile(file))
                    {
                        int index = string.IsNullOrEmpty(c.Id) ? -1 : all.FindIndex(existing => existing.Id == c.Id);
                        if (index >= 0) all[index] = WithSolution(all[index], c.ReferenceSolution); // 목록 순서는 그대로
                        else all.Add(c);
                    }
                }
                catch
                {
                    // 손상된 사용자 파일은 무시.
                }
            }
        }

        return new ChallengeRepository(all);
    }

    /// <summary>
    /// 내장 문제의 저장본에서는 고친 모범답안만 가져온다. 설명·규칙은 지금 언어의 내장 문제를 쓴다
    /// (다른 언어로 있을 때 저장한 파일이어도 화면 언어가 섞이지 않게).
    /// </summary>
    private static Challenge WithSolution(Challenge builtIn, string solution)
    {
        if (string.IsNullOrWhiteSpace(solution)) return builtIn;
        var copy = LoadJson(JsonSerializer.Serialize(builtIn, JsonOptions))[0];
        copy.ReferenceSolution = solution;
        return copy;
    }

    /// <summary>챌린지를 폴더의 {Id}.json 으로 저장한다(있으면 덮어씀).</summary>
    public static void Save(Challenge challenge, string folder)
    {
        Directory.CreateDirectory(folder);
        var options = new JsonSerializerOptions(JsonOptions)
        {
            WriteIndented = true,
            Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
        };
        File.WriteAllText(Path.Combine(folder, challenge.Id + ".json"), JsonSerializer.Serialize(challenge, options));
    }

    /// <summary>폴더에 저장된 {Id}.json 경로(없으면 null).</summary>
    public static string? SavedFile(Challenge challenge, string folder)
    {
        var path = Path.Combine(folder, challenge.Id + ".json");
        return File.Exists(path) ? path : null;
    }

    public static List<Challenge> LoadFile(string path)
    {
        var text = File.ReadAllText(path);
        return LoadJson(text);
    }

    public static List<Challenge> LoadJson(string json)
    {
        // 단일 객체 또는 배열 모두 허용.
        json = json.TrimStart();
        if (json.StartsWith("["))
            return JsonSerializer.Deserialize<List<Challenge>>(json, JsonOptions) ?? new();

        var single = JsonSerializer.Deserialize<Challenge>(json, JsonOptions);
        return single is null ? new() : new List<Challenge> { single };
    }

    /// <summary>
    /// 챌린지가 있는 모드 + 아직 비어 있어도 AI 출제 모드(리팩터링 2판, 읽어 둔 출제 팩).
    /// 순서: 내장 모드 → 리팩터링 2판 → 출제 팩(팩 순서) → 팩이 사라진 문제의 모드.
    /// </summary>
    public IReadOnlyList<string> Modes
    {
        get
        {
            var used = Challenges.Select(c => c.Mode).Distinct().ToList();
            return used.Where(m => m != ModeInfo.Refactoring2 && !ModeInfo.IsPackMode(m))
                .Append(ModeInfo.Refactoring2)
                .Concat(ModeInfo.PackModes)
                .Concat(used.Where(ModeInfo.IsPackMode))
                .Distinct()
                .ToList();
        }
    }

    public IEnumerable<Challenge> ByMode(string mode) =>
        Challenges.Where(c => c.Mode == mode);
}
