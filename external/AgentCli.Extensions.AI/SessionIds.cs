namespace AgentCli.Extensions.AI;

internal static class SessionIds
{
    // 세션 ID는 CLI 인자로 들어가므로, "-"로 시작하는 값이 옵션으로 읽히지 않게 두 CLI가 실제로 쓰는 UUID 형식만 받는다.
    public static string Check(string conversationId)
    {
        if (!Guid.TryParse(conversationId, out _))
        {
            throw new ArgumentException($"ConversationId must be a session id returned by the CLI (a UUID): '{conversationId}'.", nameof(conversationId));
        }
        return conversationId;
    }
}
