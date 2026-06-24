using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using RefactorTrainer.Core.Models;

namespace RefactorTrainer.Core.Services;

public sealed class ClaudeApiException : Exception
{
    public ClaudeApiException(string message) : base(message) { }
}

/// <summary>
/// Claude Messages API(/v1/messages)로 제출 코드를 심화 평가하는 클라이언트.
/// 외부 NuGet 없이 HttpClient + System.Text.Json만 사용한다.
/// </summary>
public sealed class ClaudeClient
{
    private const string Endpoint = "https://api.anthropic.com/v1/messages";
    public const string DefaultModel = "claude-opus-4-8";

    private static readonly HttpClient Http = new() { Timeout = TimeSpan.FromMinutes(3) };

    /// <summary>
    /// 제출 코드를 평가하고 한국어 마크다운 리뷰 텍스트를 반환한다.
    /// </summary>
    public async Task<string> EvaluateAsync(
        Challenge challenge,
        string submission,
        string apiKey,
        string? model = null,
        CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(apiKey))
            throw new ClaudeApiException("API 키가 설정되지 않았습니다. 설정에서 ANTHROPIC API 키를 입력하거나 환경변수 ANTHROPIC_API_KEY를 설정하세요.");

        model = string.IsNullOrWhiteSpace(model) ? DefaultModel : model;

        var requestBody = new
        {
            model,
            max_tokens = 8000,
            thinking = new { type = "adaptive" },
            system = BuildSystemPrompt(),
            messages = new[]
            {
                new { role = "user", content = BuildUserPrompt(challenge, submission) }
            }
        };

        var json = JsonSerializer.Serialize(requestBody);

        using var request = new HttpRequestMessage(HttpMethod.Post, Endpoint);
        request.Headers.Add("x-api-key", apiKey);
        request.Headers.Add("anthropic-version", "2023-06-01");
        request.Content = new StringContent(json, Encoding.UTF8);
        request.Content.Headers.ContentType = new MediaTypeHeaderValue("application/json");

        HttpResponseMessage response;
        try
        {
            response = await Http.SendAsync(request, ct);
        }
        catch (TaskCanceledException) when (!ct.IsCancellationRequested)
        {
            throw new ClaudeApiException("요청 시간이 초과되었습니다. 네트워크 상태를 확인하세요.");
        }
        catch (HttpRequestException ex)
        {
            throw new ClaudeApiException($"네트워크 오류로 API에 연결하지 못했습니다: {ex.Message}");
        }

        var responseText = await response.Content.ReadAsStringAsync(ct);

        if (!response.IsSuccessStatusCode)
            throw new ClaudeApiException(MapError((int)response.StatusCode, responseText));

        return ExtractText(responseText);
    }

    private static string BuildSystemPrompt() =>
        """
        당신은 Unity(C#) 및 axmol(C++) 게임 클라이언트를 다루는 시니어 엔지니어이자 코드 리뷰어입니다.
        주니어/미들 개발자가 제출한 '리팩토링 결과'를 평가합니다.

        평가 원칙:
        - 원본 코드 대비 무엇이 좋아졌고 무엇이 부족한지 구체적으로 짚습니다.
        - 단순히 "좋다/나쁘다"가 아니라, 그렇게 동작하는 '원리'(GC, 박싱, CPU 캐시, 메모리 레이아웃, 가상 호출, 결합도 등)를 근거로 설명합니다.
        - 모범 답안은 여러 형태가 가능하므로 특정 답안과 똑같은지가 아니라 '의도가 달성됐는지'로 평가합니다.
        - 기능이 깨지거나 동작이 바뀌는 회귀가 생겼다면 반드시 지적합니다.
        - 과하게 칭찬하지 말고, 실무 리뷰처럼 솔직하게 평가합니다.

        반드시 한국어 마크다운으로, 아래 4개 섹션 순서로만 답하세요:

        ## ✅ 잘한 점
        ## ⚠️ 아쉬운 점 / 놓친 점
        ## 💡 원리 설명
        ## 🎯 종합 점수
        (마지막 줄에 `점수: NN/100` 형식으로 한 줄 점수를 명시)
        """;

    private static string BuildUserPrompt(Challenge challenge, string submission) =>
        $"""
        # 평가 대상 챌린지
        - 모드: {ModeInfo.DisplayName(challenge.Mode)}
        - 주제: {challenge.Theme}
        - 난이도: {challenge.Difficulty}

        ## 문제 설명
        {challenge.Description}

        ## 채점 기준(rubric)
        {challenge.Rubric}

        ## 원본 코드 (리팩토링 전)
        ```csharp
        {challenge.BeforeCode}
        ```

        ## 참고용 모범 답안 (평가 기준으로만 활용, 유저에게 그대로 정답이라고 단정하지 말 것)
        ```csharp
        {challenge.ReferenceSolution}
        ```

        ## 유저가 제출한 리팩토링 결과 (이것을 평가하세요)
        ```csharp
        {submission}
        ```
        """;

    private static string ExtractText(string responseJson)
    {
        using var doc = JsonDocument.Parse(responseJson);
        var sb = new StringBuilder();

        if (doc.RootElement.TryGetProperty("content", out var content) &&
            content.ValueKind == JsonValueKind.Array)
        {
            foreach (var block in content.EnumerateArray())
            {
                if (block.TryGetProperty("type", out var type) &&
                    type.GetString() == "text" &&
                    block.TryGetProperty("text", out var text))
                {
                    sb.Append(text.GetString());
                }
            }
        }

        var result = sb.ToString().Trim();
        return result.Length == 0 ? "(응답이 비어 있습니다.)" : result;
    }

    private static string MapError(int status, string body)
    {
        string detail = TryExtractErrorMessage(body);
        return status switch
        {
            400 => $"잘못된 요청(400): {detail}",
            401 => "인증 실패(401): API 키가 유효하지 않습니다. 키를 다시 확인하세요.",
            403 => "권한 없음(403): 이 API 키로 해당 모델에 접근할 수 없습니다.",
            404 => $"찾을 수 없음(404): 모델 ID가 올바른지 확인하세요. {detail}",
            429 => "요청 한도 초과(429): 잠시 후 다시 시도하세요.",
            >= 500 => $"서버 오류({status}): 잠시 후 다시 시도하세요. {detail}",
            _ => $"API 오류({status}): {detail}"
        };
    }

    private static string TryExtractErrorMessage(string body)
    {
        try
        {
            using var doc = JsonDocument.Parse(body);
            if (doc.RootElement.TryGetProperty("error", out var err) &&
                err.TryGetProperty("message", out var msg))
            {
                return msg.GetString() ?? body;
            }
        }
        catch
        {
            // ignore
        }
        return body.Length > 300 ? body[..300] : body;
    }
}
