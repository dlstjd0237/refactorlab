using System.Text;
using System.Text.RegularExpressions;
using RefactorTrainer.Core.Localization;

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

    /// <summary>문제 코드 언어 id(<see cref="CodeLanguages"/>).</summary>
    public string CodeLanguage { get; init; } = CodeLanguages.CSharp;

    /// <summary>문제 코드가 나올 분야. AI 에게 "어떤 코드를 다루는 개발자인지"로 준다.</summary>
    public string Context { get; init; } = DefaultContext(CodeLanguages.CSharp);

    public static string DefaultContext(string codeLanguage) =>
        codeLanguage == CodeLanguages.CSharp ? "Unity 게임 클라이언트(MonoBehaviour·게임 로직 등)" : "게임 클라이언트";
}

/// <summary>
/// 출제 팩 읽기. 팩 하나는 packs\&lt;폴더&gt;\PACK.md 하나다(스킬의 SKILL.md 처럼).
/// <code>
/// ---
/// name: 팩 이름
/// description: 한 줄 설명
/// id: 영문-id (선택, 없으면 폴더 이름)
/// language: cpp (선택, 없으면 C#)
/// context: axmol 모바일 게임 클라이언트 (선택, 코드가 나올 분야)
/// ---
/// 첫 제목 전까지의 글 = AI 에게 주는 공통 지침
/// ## 항목 이름      ← 문제를 낼 항목. 아래 글은 그 항목 설명
/// (### 를 쓰면 ## 는 묶음 이름, ### 가 항목)
/// </code>
/// </summary>
public static class TrainingPacks
{
    public const string FileName = "PACK.md";

    /// <summary>내장 팩. 이름·설명은 지금 언어로(기법 목록은 같은 인스턴스).</summary>
    public static TrainingPack Refactoring2 => new(
        TrainingPack.BuiltInId,
        Loc.T("pack.refactoring2.name"),
        Loc.T("pack.refactoring2.description"),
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
                        errors?.Add(Loc.T("pack.error.duplicateId", folderName, pack.Id));
                    else
                        packs.Add(pack);
                }
                catch (Exception ex) // 팩 하나가 이상해도 앱은 떠야 한다(시작 중에 읽음)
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
            if (end < 0) throw new FormatException(Loc.T("pack.error.frontMatterUnclosed"));
            foreach (var line in text[4..Math.Max(end, 4)].Split('\n')) // "---\n---" 면 end == 3
            {
                int colon = line.IndexOf(':');
                if (colon > 0)
                    meta[line[..colon].Trim()] = line[(colon + 1)..].Trim().Trim('"', '\'');
            }
            int bodyStart = text.IndexOf('\n', end + 1);
            body = bodyStart < 0 ? "" : text[(bodyStart + 1)..];
        }

        var id = Slug(meta.GetValueOrDefault("id") is { Length: > 0 } rawId ? rawId : fallbackId);
        if (id.Length == 0) throw new FormatException(Loc.T("pack.error.noId"));
        if (id == TrainingPack.BuiltInId) throw new FormatException(Loc.T("pack.error.reservedId", id));

        var name = meta.GetValueOrDefault("name") is { Length: > 0 } n ? n : fallbackId;
        var description = meta.GetValueOrDefault("description") ?? "";

        // ### 가 있으면 ## 는 묶음, ### 가 항목. 없으면 ## 가 항목.
        bool grouped = TechniqueH3.IsMatch(StripFences(body));
        var guidelines = new StringBuilder();
        var items = new List<(string Group, string Name, StringBuilder Details)>();
        StringBuilder? current = null;
        StringBuilder? groupNotes = null; // ## 묶음 제목 아래 글은 그 묶음 항목들에만 붙인다
        string group = name;
        bool inFence = false;

        foreach (var line in body.Split('\n'))
        {
            if (line.TrimStart().StartsWith("```")) inFence = !inFence;

            if (!inFence && grouped && IsHeading(line, 2))
            {
                group = line[2..].Trim();
                current = groupNotes = new StringBuilder();
                continue;
            }
            if (!inFence && IsHeading(line, grouped ? 3 : 2))
            {
                current = new StringBuilder(groupNotes?.ToString());
                items.Add((group, line[(grouped ? 3 : 2)..].Trim(), current));
                continue;
            }
            (current ?? guidelines).AppendLine(line);
        }

        if (items.Count == 0)
            throw new FormatException(Loc.T("pack.error.noItems"));

        // 항목은 이름으로 찾으므로, 다른 묶음에 같은 이름이 있으면 묶음 이름을 붙여 구분한다.
        var duplicateNames = items.GroupBy(i => i.Name).Where(g => g.Count() > 1).Select(g => g.Key).ToHashSet();
        var techniques = items
            .Select(i => new RefactoringTechnique(i.Group, duplicateNames.Contains(i.Name) ? $"{i.Name} ({i.Group})" : i.Name,
                "", i.Details.ToString().Trim()))
            .ToList();
        var codeLanguage = CodeLanguages.Normalize(meta.GetValueOrDefault("language"));
        return new TrainingPack(id, name, description, guidelines.ToString().Trim(), techniques, sourcePath)
        {
            CodeLanguage = codeLanguage,
            Context = meta.GetValueOrDefault("context") is { Length: > 0 } context ? context : TrainingPack.DefaultContext(codeLanguage),
        };
    }

    /// <summary>packs 폴더에 지금 언어의 예시 팩을 만든다(이미 있으면 그대로 두고 경로만 돌려줌).</summary>
    public static string CreateSample(string folder)
    {
        var dir = Path.Combine(folder, "solid");
        var file = Path.Combine(dir, FileName);
        if (!File.Exists(file))
        {
            Directory.CreateDirectory(dir);
            File.WriteAllText(file, SampleFor(Loc.Current), new UTF8Encoding(false));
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

    /// <summary>언어별 예시 팩(한국어는 <see cref="SampleMarkdown"/>). 폴더·id 는 언어와 무관하게 solid.</summary>
    public static string SampleFor(string language) => language switch
    {
        "en" => SampleMarkdownEnglish,
        "zh-CN" => SampleMarkdownChinese,
        "ja" => SampleMarkdownJapanese,
        _ => SampleMarkdown,
    };

    public const string SampleMarkdownEnglish =
        """
        ---
        name: SOLID Principles
        description: Problems based on the five SOLID principles of object-oriented design.
        ---
        Create problems that fix the pain caused by violating the SOLID principles in Unity game client code.

        - Don't ask the learner to name the principle. Instead, make the pain of the violation visible in the code (one change spreads to many places, adding a feature means editing existing code, the code is hard to test).
        - Make the problems solvable with tools common in Unity, such as MonoBehaviour, ScriptableObject, C# events, and interfaces.
        - Deduct points for answers that over-apply the principles and just multiply tiny classes and interfaces.

        ## Single Responsibility Principle (SRP)
        A class should have only one reason to change.
        Example: one PlayerController handles input, movement, health, UI updates, and saving, so changing any of them means touching the same file.

        ## Open-Closed Principle (OCP)
        You should be able to add new features without modifying existing code.
        Example: code that needs another case in a switch statement every time a new weapon or skill type is added.

        ## Liskov Substitution Principle (LSP)
        A subclass must not break the promised behavior when used in place of its base class.
        Example: an InvincibleEnemy derived from Enemy throws an exception or does nothing in TakeDamage, so callers have to check the type.

        ## Interface Segregation Principle (ISP)
        Don't force code to depend on methods it doesn't use.
        Example: chests, doors, and NPCs all implement one giant IInteractable and end up full of empty methods.

        ## Dependency Inversion Principle (DIP)
        High-level logic should depend on abstractions (interfaces), not on concrete classes.
        Example: game logic grabs a specific save, sound, or ad implementation directly via FindObjectOfType or new, making it hard to swap or test.
        """;

    public const string SampleMarkdownChinese =
        """
        ---
        name: SOLID 原则
        description: 用面向对象设计的五个 SOLID 原则出题。
        ---
        出题内容：修复 Unity 游戏客户端代码中因违反 SOLID 原则而带来的麻烦。

        - 不要出“说出原则名称”的题，而是让违反原则带来的麻烦（一处修改要改很多地方、加一个功能就得改现有代码、难以测试）在代码中体现出来。
        - 让题目能用 MonoBehaviour、ScriptableObject、C# 事件、接口等 Unity 中常用的工具来解决。
        - 过度套用原则、只是堆砌大量小类和接口的答案要扣分。

        ## 单一职责原则 (SRP)
        一个类应该只有一个引起变化的原因。
        例：一个 PlayerController 同时负责输入、移动、生命值、UI 刷新和存档，改动其中任何一项都要动同一个文件。

        ## 开闭原则 (OCP)
        应当能在不修改现有代码的情况下添加新功能。
        例：每增加一种武器或技能，就得在 switch 语句里再加一个 case 的代码。

        ## 里氏替换原则 (LSP)
        子类放在父类的位置上，不应破坏约定的行为。
        例：继承 Enemy 的 InvincibleEnemy 在 TakeDamage 中抛出异常或什么都不做，导致调用方必须检查类型。

        ## 接口隔离原则 (ISP)
        不要让代码依赖它用不到的方法。
        例：宝箱、门、NPC 都实现同一个庞大的 IInteractable，结果都带着一堆空方法。

        ## 依赖倒置原则 (DIP)
        上层逻辑应依赖抽象（接口），而不是具体类。
        例：游戏逻辑通过 FindObjectOfType 或 new 直接抓住特定的存档、音效、广告实现，难以替换或测试。
        """;

    public const string SampleMarkdownJapanese =
        """
        ---
        name: SOLID 原則
        description: オブジェクト指向設計の SOLID 原則 5 つをもとに出題します。
        ---
        Unity ゲームクライアントのコードで、SOLID 原則に反しているために生じた不便を直す問題を出します。

        - 原則の名前を当てる問題ではなく、原則に反したことによる不便（1 つの変更が何か所にも広がる、機能を 1 つ足すのに既存コードを直す必要がある、テストしにくい）がコードに表れるようにしてください。
        - MonoBehaviour、ScriptableObject、C# イベント、インターフェースなど、Unity でよく使う道具で解けるようにしてください。
        - 原則を過剰に適用して、小さなクラスやインターフェースばかり増やした答えは減点します。

        ## 単一責任の原則 (SRP)
        クラスを変更する理由は 1 つであるべきです。
        例: 入力処理、移動、HP、UI 更新、セーブを 1 つの PlayerController がすべて担っていて、どれを直しても同じファイルに手を入れることになるコード。

        ## 開放閉鎖の原則 (OCP)
        新しい機能は既存のコードを修正せずに追加できるべきです。
        例: 武器やスキルの種類が増えるたびに switch 文に case を足さなければならないコード。

        ## リスコフの置換原則 (LSP)
        サブクラスは親クラスの代わりに使っても、約束した振る舞いを壊してはいけません。
        例: Enemy を継承した InvincibleEnemy が TakeDamage で例外を投げたり何もしなかったりするため、呼び出し側が型を調べなければならないコード。

        ## インターフェース分離の原則 (ISP)
        使わないメソッドに依存させないようにします。
        例: 宝箱、扉、NPC がすべて 1 つの巨大な IInteractable を実装していて、空のメソッドだらけになっているコード。

        ## 依存性逆転の原則 (DIP)
        上位のロジックは具象クラスではなく、抽象（インターフェース）に依存すべきです。
        例: ゲームロジックが FindObjectOfType や new で特定のセーブ・サウンド・広告の実装を直接つかんでいて、差し替えやテストが難しいコード。
        """;
}
