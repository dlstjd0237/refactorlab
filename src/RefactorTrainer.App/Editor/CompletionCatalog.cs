using System.Text.RegularExpressions;

namespace RefactorTrainer.App.Editor;

/// <summary>
/// 자동완성 후보. C# 키워드 + 자주 쓰는 Unity API + 현재 코드의 식별자를 합쳐 제공한다.
/// (의미 분석 기반이 아닌, IDE의 단어/키워드 자동완성 수준)
/// </summary>
public static class CompletionCatalog
{
    private static readonly (string text, string kind, string desc)[] Static =
    {
        // C# 키워드
        ("public", "키워드", ""), ("private", "키워드", ""), ("protected", "키워드", ""),
        ("internal", "키워드", ""), ("static", "키워드", ""), ("readonly", "키워드", ""),
        ("const", "키워드", ""), ("abstract", "키워드", ""), ("virtual", "키워드", ""),
        ("override", "키워드", ""), ("sealed", "키워드", ""), ("partial", "키워드", ""),
        ("class", "키워드", ""), ("struct", "키워드", ""), ("interface", "키워드", ""),
        ("enum", "키워드", ""), ("namespace", "키워드", ""), ("using", "키워드", ""),
        ("return", "키워드", ""), ("if", "키워드", ""), ("else", "키워드", ""),
        ("for", "키워드", ""), ("foreach", "키워드", ""), ("while", "키워드", ""),
        ("switch", "키워드", ""), ("case", "키워드", ""), ("break", "키워드", ""),
        ("continue", "키워드", ""), ("new", "키워드", ""), ("this", "키워드", ""),
        ("base", "키워드", ""), ("null", "키워드", ""), ("true", "키워드", ""),
        ("false", "키워드", ""), ("var", "키워드", ""), ("void", "키워드", ""),
        ("event", "키워드", ""), ("get", "키워드", ""), ("set", "키워드", ""),
        ("yield", "키워드", ""), ("in", "키워드", ""), ("out", "키워드", ""),
        ("bool", "타입", ""), ("int", "타입", ""), ("float", "타입", ""),
        ("double", "타입", ""), ("string", "타입", ""), ("object", "타입", ""),

        // .NET 컬렉션
        ("List", "타입", "System.Collections.Generic"),
        ("Dictionary", "타입", "System.Collections.Generic"),
        ("Queue", "타입", "System.Collections.Generic"),
        ("Stack", "타입", "System.Collections.Generic"),
        ("HashSet", "타입", "System.Collections.Generic"),
        ("IEnumerator", "타입", "코루틴 반환형"),
        ("Action", "타입", "System — 델리게이트"),
        ("Func", "타입", "System — 델리게이트"),

        // Unity 라이프사이클 / 핵심 타입
        ("MonoBehaviour", "Unity", "스크립트 베이스 클래스"),
        ("Awake", "Unity", "생성 시 1회 — 캐싱에 적합"),
        ("Start", "Unity", "첫 프레임 전 1회"),
        ("Update", "Unity", "매 프레임"),
        ("FixedUpdate", "Unity", "물리 프레임"),
        ("LateUpdate", "Unity", "Update 이후"),
        ("OnEnable", "Unity", ""), ("OnDisable", "Unity", ""), ("OnDestroy", "Unity", ""),
        ("GameObject", "Unity", ""), ("Transform", "Unity", ""),
        ("Rigidbody", "Unity", ""), ("Rigidbody2D", "Unity", ""),
        ("Collider", "Unity", ""), ("Component", "Unity", ""),
        ("Vector2", "Unity", ""), ("Vector3", "Unity", ""), ("Quaternion", "Unity", ""),
        ("Mathf", "Unity", ""), ("Time", "Unity", ""), ("Input", "Unity", ""),
        ("Debug", "Unity", ""), ("Camera", "Unity", ""), ("Color", "Unity", ""),
        ("Coroutine", "Unity", ""), ("WaitForSeconds", "Unity", ""),
        ("Animator", "Unity", ""), ("AudioSource", "Unity", ""), ("AudioClip", "Unity", ""),
        ("ScriptableObject", "Unity", ""), ("SerializeField", "Unity", "인스펙터 주입 어트리뷰트"),

        // Unity 자주 쓰는 멤버/메서드
        ("transform", "멤버", "this.transform 캐시 프로퍼티"),
        ("gameObject", "멤버", ""),
        ("GetComponent", "메서드", "Awake/Start에서 캐싱 권장"),
        ("TryGetComponent", "메서드", "할당 없는 컴포넌트 조회"),
        ("GetComponentInChildren", "메서드", ""),
        ("AddComponent", "메서드", ""),
        ("Instantiate", "메서드", "잦은 호출 시 풀링 고려"),
        ("Destroy", "메서드", "잦은 호출 시 풀링 고려"),
        ("SetActive", "메서드", "풀링 시 활성/비활성 토글"),
        ("StartCoroutine", "메서드", ""), ("StopCoroutine", "메서드", ""),
        ("Enqueue", "메서드", ""), ("Dequeue", "메서드", ""),
        ("Clear", "메서드", "컬렉션 재사용"),
        ("Add", "메서드", ""), ("Contains", "메서드", ""),
        ("deltaTime", "멤버", "Time.deltaTime"),
        ("fixedDeltaTime", "멤버", ""),
        ("position", "멤버", ""), ("rotation", "멤버", ""), ("localPosition", "멤버", ""),
        ("forward", "멤버", ""), ("up", "멤버", ""), ("right", "멤버", ""),
        ("magnitude", "멤버", "sqrt 포함"),
        ("sqrMagnitude", "멤버", "거리 비교 시 권장(제곱근 회피)"),
        ("normalized", "멤버", ""),
        ("Distance", "메서드", "비교만 할 땐 sqrMagnitude 권장"),
        ("Log", "메서드", "Debug.Log"), ("LogWarning", "메서드", ""), ("LogError", "메서드", ""),
        ("GetAxis", "메서드", "Input.GetAxis"),
        ("GetKey", "메서드", ""), ("GetKeyDown", "메서드", ""),
        ("SetPositionAndRotation", "메서드", ""),
        ("Translate", "메서드", ""), ("Rotate", "메서드", ""),
        ("Invoke", "메서드", "이벤트 호출: HealthChanged?.Invoke(..)"),
        ("Mathf.Clamp", "메서드", ""), ("Mathf.Lerp", "메서드", ""),
        ("PlayerPrefs", "Unity", "간단 영속화"),
    };

    private static readonly Regex WordPattern = new(@"[A-Za-z_][A-Za-z0-9_]*", RegexOptions.Compiled);

    private static readonly HashSet<string> StaticTexts =
        new(Static.Select(s => s.text), StringComparer.Ordinal);

    /// <summary>
    /// 정적 후보 + 주어진 코드 텍스트들에서 추출한 식별자.
    /// </summary>
    public static List<CompletionData> Build(params string[] codeTexts)
    {
        var list = new List<CompletionData>(Static.Length + 64);

        foreach (var (text, kind, desc) in Static)
            list.Add(new CompletionData(text, kind, desc, Priority(kind)));

        var seen = new HashSet<string>(StaticTexts, StringComparer.Ordinal);
        foreach (var code in codeTexts)
        {
            if (string.IsNullOrEmpty(code)) continue;
            foreach (Match m in WordPattern.Matches(code))
            {
                var w = m.Value;
                if (w.Length < 3) continue;        // 너무 짧은 토큰 제외
                if (!seen.Add(w)) continue;        // 중복 제외
                list.Add(new CompletionData(w, "코드", "현재 코드의 식별자", 0.5));
            }
        }

        return list;
    }

    private static double Priority(string kind) => kind switch
    {
        "Unity" => 2.0,
        "메서드" => 1.8,
        "멤버" => 1.6,
        "타입" => 1.4,
        _ => 1.0
    };
}
