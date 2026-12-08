using System.Text;
using System.Text.RegularExpressions;

namespace RefactorTrainer.Core.Services;

/// <summary>
/// AI 출제 기준 묶음(출제 팩). 「리팩터링 2판」은 내장이고, 나머지는 packs 폴더의 PACK.md 로 유저가 추가한다.
/// Guidelines 는 AI 에게 주는 공통 지침, Techniques 는 문제를 낼 항목들.
/// </summary>
public sealed record TrainingPack(string Id, string Name, string Description, string Guidelines,
    IReadOnlyList<RefactoringTechnique> Techniques, string? SourcePath = null)
{
    public const string BuiltInId = "refactoring2";

    public bool IsBuiltIn => Id == BuiltInId;

    /// <summary>이 팩으로 만든 문제의 모드.</summary>
    public string Mode => IsBuiltIn ? ModeInfo.Refactoring2 : ModeInfo.PackPrefix + Id;

    /// <summary>만든 문제 Id 의 앞부분(기존 리팩터링 2판 문제와 맞춰 r2).</summary>
    public string IdPrefix => IsBuiltIn ? "r2" : Id;
}

/// <summary>
/// 출제 팩 읽기. 팩 하나는 packs\&lt;폴더&gt;\PACK.md 하나다(스킬의 SKILL.md 처럼).
/// <code>
/// ---
/// name: 팩 이름
/// description: 한 줄 설명
/// id: 영문-id (선택, 없으면 폴더 이름)
/// ---
/// 첫 제목 전까지의 글 = AI 에게 주는 공통 지침
/// ## 항목 이름      ← 문제를 낼 항목. 아래 글은 그 항목 설명
/// (### 를 쓰면 ## 는 묶음 이름, ### 가 항목)
/// </code>
/// </summary>
public static class TrainingPacks
{
    public const string FileName = "PACK.md";

    public static TrainingPack Refactoring2 { get; } = new(
        TrainingPack.BuiltInId,
        "리팩터링 2판",
        "마틴 파울러 「리팩터링 2판」 카탈로그(6~12장) 66개 기법.",
        "",
        RefactoringCatalog.All);

    private static readonly Regex TechniqueH3 = new(@"^###[ \t]+\S", RegexOptions.Multiline);

    /// <summary>내장 팩 + 폴더의 팩들. 읽지 못한 팩은 errors 에 이유를 담고 건너뛴다. 모드 이름표도 갱신한다.</summary>
    public static List<TrainingPack> Load(string? folder, List<string>? errors = null)
    {
        var packs = new List<TrainingPack> { Refactoring2 };

        if (!string.IsNullOrWhiteSpace(folder) && Directory.Exists(folder))
        {
            foreach (var dir in Directory.EnumerateDirectories(folder).OrderBy(d => d, StringComparer.OrdinalIgnoreCase))
            {
                var file = Path.Combine(dir, FileName);
                if (!File.Exists(file)) continue;

                var folderName = Path.GetFileName(dir);
                try
                {
                    var pack = Parse(File.ReadAllText(file), folderName, file);
                    if (packs.Any(p => p.Id == pack.Id))
                        errors?.Add($"{folderName}: id '{pack.Id}' 가 다른 팩과 겹칩니다.");
                    else
                        packs.Add(pack);
                }
                catch (Exception ex) when (ex is FormatException or IOException or UnauthorizedAccessException)
                {
                    errors?.Add($"{folderName}: {ex.Message}");
                }
            }
        }

        ModeInfo.SetPacks(packs);
        return packs;
    }

    public static TrainingPack Parse(string text, string fallbackId, string? sourcePath = null)
    {
        text = text.Replace("\r\n", "\n").TrimStart('﻿');
        var meta = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        var body = text;

        if (text.StartsWith("---\n"))
        {
            int end = text.IndexOf("\n---", 3, StringComparison.Ordinal);
            if (end < 0) throw new FormatException("머리말(---)이 닫히지 않았습니다.");
            foreach (var line in text[4..end].Split('\n'))
            {
                int colon = line.IndexOf(':');
                if (colon > 0)
                    meta[line[..colon].Trim()] = line[(colon + 1)..].Trim().Trim('"', '\'');
            }
            int bodyStart = text.IndexOf('\n', end + 1);
            body = bodyStart < 0 ? "" : text[(bodyStart + 1)..];
        }

        var id = Slug(meta.GetValueOrDefault("id") is { Length: > 0 } rawId ? rawId : fallbackId);
        if (id.Length == 0) throw new FormatException("id 를 만들 수 없습니다. 머리말에 id: 를 영문으로 적어 주세요.");
        if (id == TrainingPack.BuiltInId) throw new FormatException($"id '{id}' 는 내장 팩이 씁니다.");

        var name = meta.GetValueOrDefault("name") is { Length: > 0 } n ? n : fallbackId;
        var description = meta.GetValueOrDefault("description") ?? "";

        // ### 가 있으면 ## 는 묶음, ### 가 항목. 없으면 ## 가 항목.
        bool grouped = TechniqueH3.IsMatch(StripFences(body));
        var guidelines = new StringBuilder();
        var items = new List<(string Group, string Name, StringBuilder Details)>();
        StringBuilder? current = null;
        string group = name;
        bool inFence = false;

        foreach (var line in body.Split('\n'))
        {
            if (line.TrimStart().StartsWith("```")) inFence = !inFence;

            if (!inFence && grouped && IsHeading(line, 2))
            {
                group = line[2..].Trim();
                current = null;
                continue;
            }
            if (!inFence && IsHeading(line, grouped ? 3 : 2))
            {
                current = new StringBuilder();
                items.Add((group, line[(grouped ? 3 : 2)..].Trim(), current));
                continue;
            }
            (current ?? guidelines).AppendLine(line);
        }

        if (items.Count == 0)
            throw new FormatException("문제를 낼 항목이 없습니다. '## 항목 이름' 제목을 하나 이상 적어 주세요.");

        var techniques = items
            .Select(i => new RefactoringTechnique(i.Group, i.Name, "", i.Details.ToString().Trim()))
            .ToList();
        return new TrainingPack(id, name, description, guidelines.ToString().Trim(), techniques, sourcePath);
    }

    /// <summary>packs 폴더에 예시 팩을 만든다(이미 있으면 그대로 두고 경로만 돌려줌).</summary>
    public static string CreateSample(string folder)
    {
        var dir = Path.Combine(folder, "solid");
        var file = Path.Combine(dir, FileName);
        if (!File.Exists(file))
        {
            Directory.CreateDirectory(dir);
            File.WriteAllText(file, SampleMarkdown, new UTF8Encoding(false));
        }
        return file;
    }

    private static bool IsHeading(string line, int level) =>
        line.Length > level + 1 && line.StartsWith(new string('#', level)) && line[level] is ' ' or '\t';

    private static string StripFences(string body) => Regex.Replace(body, @"^\s*```[\s\S]*?^\s*```", "", RegexOptions.Multiline);

    /// <summary>파일 이름에 쓸 수 있는 id: 글자·숫자·-·_ 만, 공백은 -.</summary>
    internal static string Slug(string raw)
    {
        var sb = new StringBuilder();
        foreach (var c in raw.Trim().ToLowerInvariant())
        {
            if (char.IsLetterOrDigit(c) || c is '-' or '_') sb.Append(c);
            else if (char.IsWhiteSpace(c) && sb.Length > 0 && sb[^1] != '-') sb.Append('-');
        }
        return sb.ToString().Trim('-');
    }

    public const string SampleMarkdown =
        """
        ---
        name: SOLID 원칙
        description: 객체지향 설계 원칙 SOLID 다섯 가지로 문제를 냅니다.
        ---
        Unity 게임 클라이언트 코드에서 SOLID 원칙을 어겨 생긴 불편을 고치는 문제를 냅니다.

        - 원칙 이름을 맞히는 문제가 아니라, 원칙을 어겨서 생긴 불편(수정할 곳이 여러 군데로 퍼짐, 기능 하나 추가에 기존 코드를 고쳐야 함, 테스트하기 어려움)이 코드에서 드러나게 만드세요.
        - MonoBehaviour, ScriptableObject, C# 이벤트, 인터페이스처럼 Unity 에서 흔히 쓰는 도구로 풀 수 있게 하세요.
        - 원칙을 지나치게 적용해 작은 클래스와 인터페이스만 잔뜩 늘린 답은 감점합니다.

        ## 단일 책임 원칙 (SRP)
        클래스가 바뀌는 이유는 하나여야 합니다.
        예: 입력 처리, 이동, 체력, UI 갱신, 저장을 한 PlayerController 가 모두 맡고 있어 어느 하나를 고쳐도 같은 파일을 건드리는 코드.

        ## 개방-폐쇄 원칙 (OCP)
        새 기능은 기존 코드를 고치지 않고 추가할 수 있어야 합니다.
        예: 무기·스킬 종류가 늘 때마다 switch 문에 case 를 더해야 하는 코드.

        ## 리스코프 치환 원칙 (LSP)
        자식 클래스는 부모 클래스 자리에 넣어도 약속한 동작을 깨지 않아야 합니다.
        예: Enemy 를 상속한 InvincibleEnemy 가 TakeDamage 에서 예외를 던지거나 아무것도 하지 않아 호출하는 쪽이 타입을 검사해야 하는 코드.

        ## 인터페이스 분리 원칙 (ISP)
        쓰지 않는 메서드에 의존하게 만들지 않습니다.
        예: 상자, 문, NPC 가 모두 하나의 거대한 IInteractable 을 구현하느라 빈 메서드를 잔뜩 가진 코드.

        ## 의존 역전 원칙 (DIP)
        상위 로직은 구체 클래스가 아니라 추상(인터페이스)에 의존해야 합니다.
        예: 게임 로직이 FindObjectOfType 이나 new 로 특정 저장·사운드·광고 구현을 직접 붙잡고 있어 바꾸거나 테스트하기 어려운 코드.
        """;
}
