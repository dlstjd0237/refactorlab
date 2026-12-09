using System.Text.RegularExpressions;
using RefactorTrainer.Core.Localization;

namespace RefactorTrainer.App.Editor;

/// <summary>
/// 자동완성 후보. C# 키워드 + 자주 쓰는 Unity API + 현재 코드의 식별자를 합쳐 제공한다.
/// (의미 분석 기반이 아닌, IDE의 단어/키워드 자동완성 수준)
/// </summary>
public static class CompletionCatalog
{
    // kind: 종류 id(completion.kind.<id> 로 표시). desc: "completion." 으로 시작하면 문장 키, 아니면 그대로(코드·네임스페이스).
    private static readonly (string text, string kind, string desc)[] Static =
    {
        // C# 키워드
        ("public", "keyword", ""), ("private", "keyword", ""), ("protected", "keyword", ""),
        ("internal", "keyword", ""), ("static", "keyword", ""), ("readonly", "keyword", ""),
        ("const", "keyword", ""), ("abstract", "keyword", ""), ("virtual", "keyword", ""),
        ("override", "keyword", ""), ("sealed", "keyword", ""), ("partial", "keyword", ""),
        ("class", "keyword", ""), ("struct", "keyword", ""), ("interface", "keyword", ""),
        ("enum", "keyword", ""), ("namespace", "keyword", ""), ("using", "keyword", ""),
        ("return", "keyword", ""), ("if", "keyword", ""), ("else", "keyword", ""),
        ("for", "keyword", ""), ("foreach", "keyword", ""), ("while", "keyword", ""),
        ("switch", "keyword", ""), ("case", "keyword", ""), ("break", "keyword", ""),
        ("continue", "keyword", ""), ("new", "keyword", ""), ("this", "keyword", ""),
        ("base", "keyword", ""), ("null", "keyword", ""), ("true", "keyword", ""),
        ("false", "keyword", ""), ("var", "keyword", ""), ("void", "keyword", ""),
        ("event", "keyword", ""), ("get", "keyword", ""), ("set", "keyword", ""),
        ("yield", "keyword", ""), ("in", "keyword", ""), ("out", "keyword", ""),
        ("bool", "type", ""), ("int", "type", ""), ("float", "type", ""),
        ("double", "type", ""), ("string", "type", ""), ("object", "type", ""),

        // .NET 컬렉션
        ("List", "type", "System.Collections.Generic"),
        ("Dictionary", "type", "System.Collections.Generic"),
        ("Queue", "type", "System.Collections.Generic"),
        ("Stack", "type", "System.Collections.Generic"),
        ("HashSet", "type", "System.Collections.Generic"),
        ("IEnumerator", "type", "completion.coroutineReturn"),
        ("Action", "type", "completion.delegate"),
        ("Func", "type", "completion.delegate"),

        // Unity 라이프사이클 / 핵심 타입
        ("MonoBehaviour", "unity", "completion.monoBehaviour"),
        ("Awake", "unity", "completion.awake"),
        ("Start", "unity", "completion.start"),
        ("Update", "unity", "completion.update"),
        ("FixedUpdate", "unity", "completion.fixedUpdate"),
        ("LateUpdate", "unity", "completion.lateUpdate"),
        ("OnEnable", "unity", ""), ("OnDisable", "unity", ""), ("OnDestroy", "unity", ""),
        ("GameObject", "unity", ""), ("Transform", "unity", ""),
        ("Rigidbody", "unity", ""), ("Rigidbody2D", "unity", ""),
        ("Collider", "unity", ""), ("Component", "unity", ""),
        ("Vector2", "unity", ""), ("Vector3", "unity", ""), ("Quaternion", "unity", ""),
        ("Mathf", "unity", ""), ("Time", "unity", ""), ("Input", "unity", ""),
        ("Debug", "unity", ""), ("Camera", "unity", ""), ("Color", "unity", ""),
        ("Coroutine", "unity", ""), ("WaitForSeconds", "unity", ""),
        ("Animator", "unity", ""), ("AudioSource", "unity", ""), ("AudioClip", "unity", ""),
        ("ScriptableObject", "unity", ""), ("SerializeField", "unity", "completion.serializeField"),

        // Unity 자주 쓰는 멤버/메서드
        ("transform", "member", "completion.transform"),
        ("gameObject", "member", ""),
        ("GetComponent", "method", "completion.getComponent"),
        ("TryGetComponent", "method", "completion.tryGetComponent"),
        ("GetComponentInChildren", "method", ""),
        ("AddComponent", "method", ""),
        ("Instantiate", "method", "completion.pooling"),
        ("Destroy", "method", "completion.pooling"),
        ("SetActive", "method", "completion.setActive"),
        ("StartCoroutine", "method", ""), ("StopCoroutine", "method", ""),
        ("Enqueue", "method", ""), ("Dequeue", "method", ""),
        ("Clear", "method", "completion.clear"),
        ("Add", "method", ""), ("Contains", "method", ""),
        ("deltaTime", "member", "Time.deltaTime"),
        ("fixedDeltaTime", "member", ""),
        ("position", "member", ""), ("rotation", "member", ""), ("localPosition", "member", ""),
        ("forward", "member", ""), ("up", "member", ""), ("right", "member", ""),
        ("magnitude", "member", "completion.magnitude"),
        ("sqrMagnitude", "member", "completion.sqrMagnitude"),
        ("normalized", "member", ""),
        ("Distance", "method", "completion.distance"),
        ("Log", "method", "Debug.Log"), ("LogWarning", "method", ""), ("LogError", "method", ""),
        ("GetAxis", "method", "Input.GetAxis"),
        ("GetKey", "method", ""), ("GetKeyDown", "method", ""),
        ("SetPositionAndRotation", "method", ""),
        ("Translate", "method", ""), ("Rotate", "method", ""),
        ("Invoke", "method", "completion.invoke"),
        ("Mathf.Clamp", "method", ""), ("Mathf.Lerp", "method", ""),
        ("PlayerPrefs", "unity", "completion.playerPrefs"),
    };

    private static readonly Regex WordPattern = new(@"[A-Za-z_][A-Za-z0-9_]*", RegexOptions.Compiled);

    private static readonly HashSet<string> StaticTexts =
        new(Static.Select(s => s.text), StringComparer.Ordinal);

    /// <summary>
    /// 정적 후보(C# 문제일 때만) + 주어진 코드 텍스트들에서 추출한 식별자.
    /// </summary>
    public static List<CompletionData> Build(bool csharp, params string[] codeTexts)
    {
        var list = new List<CompletionData>(Static.Length + 64);

        if (csharp)
            foreach (var (text, kind, desc) in Static)
                list.Add(new CompletionData(text, KindLabel(kind), Describe(desc), Priority(kind)));

        var codeKind = KindLabel("code");
        var identifier = Loc.T("completion.identifier");

        var seen = new HashSet<string>(csharp ? StaticTexts : [], StringComparer.Ordinal);
        foreach (var code in codeTexts)
        {
            if (string.IsNullOrEmpty(code)) continue;
            foreach (Match m in WordPattern.Matches(code))
            {
                var w = m.Value;
                if (w.Length < 3) continue;        // 너무 짧은 토큰 제외
                if (!seen.Add(w)) continue;        // 중복 제외
                list.Add(new CompletionData(w, codeKind, identifier, 0.5));
            }
        }

        return list;
    }

    private static double Priority(string kind) => kind switch
    {
        "unity" => 2.0,
        "method" => 1.8,
        "member" => 1.6,
        "type" => 1.4,
        _ => 1.0
    };

    private static string KindLabel(string kind) => Loc.T("completion.kind." + kind);

    private static string Describe(string desc) =>
        desc.StartsWith("completion.", StringComparison.Ordinal) ? Loc.T(desc) : desc;
}
