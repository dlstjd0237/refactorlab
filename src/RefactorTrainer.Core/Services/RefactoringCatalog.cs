namespace RefactorTrainer.Core.Services;

/// <summary>출제 단위 기법. Chapter 는 묶음(장·분류), Details 는 출제 팩이 AI 에게 주는 설명(없으면 빈 값).</summary>
public sealed record RefactoringTechnique(string Chapter, string KoreanName, string EnglishName, string Details = "")
{
    /// <summary>문제 데이터·AI 에게 쓰는 이름(언어와 무관하게 고정).</summary>
    public string DisplayName => string.IsNullOrWhiteSpace(EnglishName) ? KoreanName : $"{KoreanName} ({EnglishName})";

    /// <summary>
    /// 화면에 보일 이름. 리팩터링 2판 기법은 한국어 → 한국어판 이름, 영어 → 원서 이름,
    /// 그 밖의 언어 → technique.&lt;영문 이름&gt; 번역(없으면 영문). 출제 팩 항목은 쓴 그대로.
    /// </summary>
    public string LocalizedName =>
        string.IsNullOrWhiteSpace(EnglishName) || Localization.Loc.Current == Localization.Loc.Korean ? KoreanName
        : Localization.Loc.Current == Localization.Loc.English ? EnglishName
        : Localization.Loc.TryCurrent("technique." + EnglishName) ?? EnglishName;

    /// <summary>"6장 ..." 같은 장 이름의 번호(없으면 null).</summary>
    public int? ChapterNumber =>
        int.TryParse(new string(Chapter.TakeWhile(char.IsDigit).ToArray()), out var n) ? n : null;
}

/// <summary>마틴 파울러 「리팩터링 2판」 카탈로그(6~12장)의 기법 이름.</summary>
public static class RefactoringCatalog
{
    public static IReadOnlyList<RefactoringTechnique> All { get; } = Build();

    private static List<RefactoringTechnique> Build()
    {
        var chapters = new (string Chapter, (string Korean, string English)[] Techniques)[]
        {
            ("6장 기본적인 리팩터링", new[]
            {
                ("함수 추출하기", "Extract Function"),
                ("함수 인라인하기", "Inline Function"),
                ("변수 추출하기", "Extract Variable"),
                ("변수 인라인하기", "Inline Variable"),
                ("함수 선언 바꾸기", "Change Function Declaration"),
                ("변수 캡슐화하기", "Encapsulate Variable"),
                ("변수 이름 바꾸기", "Rename Variable"),
                ("매개변수 객체 만들기", "Introduce Parameter Object"),
                ("여러 함수를 클래스로 묶기", "Combine Functions into Class"),
                ("여러 함수를 변환 함수로 묶기", "Combine Functions into Transform"),
                ("단계 쪼개기", "Split Phase"),
            }),
            ("7장 캡슐화", new[]
            {
                ("레코드 캡슐화하기", "Encapsulate Record"),
                ("컬렉션 캡슐화하기", "Encapsulate Collection"),
                ("기본형을 객체로 바꾸기", "Replace Primitive with Object"),
                ("임시 변수를 질의 함수로 바꾸기", "Replace Temp with Query"),
                ("클래스 추출하기", "Extract Class"),
                ("클래스 인라인하기", "Inline Class"),
                ("위임 숨기기", "Hide Delegate"),
                ("중개자 제거하기", "Remove Middle Man"),
                ("알고리즘 교체하기", "Substitute Algorithm"),
            }),
            ("8장 기능 이동", new[]
            {
                ("함수 옮기기", "Move Function"),
                ("필드 옮기기", "Move Field"),
                ("문장을 함수로 옮기기", "Move Statements into Function"),
                ("문장을 호출한 곳으로 옮기기", "Move Statements to Callers"),
                ("인라인 코드를 함수 호출로 바꾸기", "Replace Inline Code with Function Call"),
                ("문장 슬라이드하기", "Slide Statements"),
                ("반복문 쪼개기", "Split Loop"),
                ("반복문을 파이프라인으로 바꾸기", "Replace Loop with Pipeline"),
                ("죽은 코드 제거하기", "Remove Dead Code"),
            }),
            ("9장 데이터 조직화", new[]
            {
                ("변수 쪼개기", "Split Variable"),
                ("필드 이름 바꾸기", "Rename Field"),
                ("파생 변수를 질의 함수로 바꾸기", "Replace Derived Variable with Query"),
                ("참조를 값으로 바꾸기", "Change Reference to Value"),
                ("값을 참조로 바꾸기", "Change Value to Reference"),
                ("매직 리터럴 바꾸기", "Replace Magic Literal"),
            }),
            ("10장 조건부 로직 간소화", new[]
            {
                ("조건문 분해하기", "Decompose Conditional"),
                ("조건식 통합하기", "Consolidate Conditional Expression"),
                ("중첩 조건문을 보호 구문으로 바꾸기", "Replace Nested Conditional with Guard Clauses"),
                ("조건부 로직을 다형성으로 바꾸기", "Replace Conditional with Polymorphism"),
                ("특이 케이스 추가하기", "Introduce Special Case"),
                ("어서션 추가하기", "Introduce Assertion"),
                ("제어 플래그를 탈출문으로 바꾸기", "Replace Control Flag with Break"),
            }),
            ("11장 API 리팩터링", new[]
            {
                ("질의 함수와 변경 함수 분리하기", "Separate Query from Modifier"),
                ("함수 매개변수화하기", "Parameterize Function"),
                ("플래그 인수 제거하기", "Remove Flag Argument"),
                ("객체 통째로 넘기기", "Preserve Whole Object"),
                ("매개변수를 질의 함수로 바꾸기", "Replace Parameter with Query"),
                ("질의 함수를 매개변수로 바꾸기", "Replace Query with Parameter"),
                ("세터 제거하기", "Remove Setting Method"),
                ("생성자를 팩터리 함수로 바꾸기", "Replace Constructor with Factory Function"),
                ("함수를 명령으로 바꾸기", "Replace Function with Command"),
                ("명령을 함수로 바꾸기", "Replace Command with Function"),
                ("수정된 값 반환하기", "Return Modified Value"),
                ("오류 코드를 예외로 바꾸기", "Replace Error Code with Exception"),
                ("예외를 사전확인으로 바꾸기", "Replace Exception with Precheck"),
            }),
            ("12장 상속 다루기", new[]
            {
                ("메서드 올리기", "Pull Up Method"),
                ("필드 올리기", "Pull Up Field"),
                ("생성자 본문 올리기", "Pull Up Constructor Body"),
                ("메서드 내리기", "Push Down Method"),
                ("필드 내리기", "Push Down Field"),
                ("타입 코드를 서브클래스로 바꾸기", "Replace Type Code with Subclasses"),
                ("서브클래스 제거하기", "Remove Subclass"),
                ("슈퍼클래스 추출하기", "Extract Superclass"),
                ("계층 합치기", "Collapse Hierarchy"),
                ("서브클래스를 위임으로 바꾸기", "Replace Subclass with Delegate"),
                ("슈퍼클래스를 위임으로 바꾸기", "Replace Superclass with Delegate"),
            }),
        };

        return chapters
            .SelectMany(chapter => chapter.Techniques.Select(t => new RefactoringTechnique(chapter.Chapter, t.Korean, t.English)))
            .ToList();
    }
}
