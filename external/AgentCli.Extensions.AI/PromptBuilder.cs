using System.Text;
using Microsoft.Extensions.AI;

namespace AgentCli.Extensions.AI;

internal sealed record Prompt(string Text, string? Instructions)
{
    public IReadOnlyList<DataContent> Images { get; init; } = [];

    public static string FileExtension(string mediaType) => mediaType switch
    {
        "image/png" => ".png",
        "image/jpeg" => ".jpg",
        "image/gif" => ".gif",
        _ => ".webp",
    };
}

internal static class PromptBuilder
{
    private static readonly string[] SupportedImageMediaTypes = ["image/png", "image/jpeg", "image/gif", "image/webp"];

    public static Prompt Build(IEnumerable<ChatMessage> messages, ChatOptions? options)
    {
        var instructions = new List<string>();
        if (!string.IsNullOrEmpty(options?.Instructions))
        {
            instructions.Add(options.Instructions);
        }
        var conversation = new List<ChatMessage>();
        foreach (var message in messages)
        {
            if (message.Role == ChatRole.System)
            {
                instructions.Add(message.Text);
            }
            else
            {
                conversation.Add(message);
            }
        }
        var instructionText = instructions.Count == 0 ? null : string.Join("\n\n", instructions);
        if (conversation.Count == 0)
        {
            return new Prompt("", instructionText);
        }

        var question = conversation[^1].Text;
        var images = ReadImages(conversation[^1]);
        if (options?.ConversationId != null || conversation.Count == 1)
        {
            return new Prompt(question, instructionText) { Images = images };
        }

        // CLI에 대화 기록을 넘길 방법이 없어, 새 세션이면 이전 대화를 글로 묶어 질문 앞에 붙인다.
        var text = new StringBuilder("Previous conversation:\n");
        for (var index = 0; index < conversation.Count - 1; index++)
        {
            text.Append('[').Append(conversation[index].Role.Value).Append("] ").Append(conversation[index].Text).Append('\n');
        }
        text.Append("\nQuestion:\n").Append(question);
        return new Prompt(text.ToString(), instructionText) { Images = images };
    }

    private static List<DataContent> ReadImages(ChatMessage message)
    {
        var images = new List<DataContent>();
        foreach (var content in message.Contents.OfType<DataContent>())
        {
            if (!SupportedImageMediaTypes.Contains(content.MediaType, StringComparer.OrdinalIgnoreCase))
            {
                throw new ArgumentException($"Unsupported attachment media type '{content.MediaType}'. Only image/png, image/jpeg, image/gif and image/webp are supported.", nameof(message));
            }
            images.Add(content);
        }
        return images;
    }
}
